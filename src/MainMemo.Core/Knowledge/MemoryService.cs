using MainMemo.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace MainMemo.Core.Knowledge;

/// <summary>Escrita, histórico e lixeira de memórias.</summary>
public class MemoryService(MemoDb db, Access access, LinkService links, TimeProvider time)
{
    public const int MaxPartsPerWrite = 20;
    public static readonly TimeSpan TrashRetention = TimeSpan.FromDays(7);

    /// <summary>RN-10 e RN-20: tudo ou nada; conteúdo idêntico no subtópico devolve o existente.</summary>
    public async Task<WriteResult> Write(Actor actor, WriteRequest request)
    {
        actor.Require(Actor.Write);
        var content = TextRules.Content(request.Content);
        if (request.Parts?.Count > MaxPartsPerWrite) throw DomainException.Validation($"Envie no máximo {MaxPartsPerWrite} partes por chamada.");
        var parts = (request.Parts ?? []).Select(p => TextRules.Content(p, field: "conteúdo da parte")).ToList();
        return await db.InTransaction(async () =>
        {
            var subtopic = await access.Node<Subtopic>(actor, request.SubtopicId);
            var (memory, created) = await FindOrAdd(actor, subtopic, content, request.External);
            var partIds = new List<long>();
            foreach (var text in parts)
            {
                var (part, _) = await FindOrAdd(actor, subtopic, text, request.External);
                partIds.Add(part.Id);
                if (!await db.Links.AnyAsync(l => l.SourceId == memory.Id && l.TargetId == part.Id)) await links.Link(actor, memory.Id, part.Id, "part");
                await db.SaveChangesAsync();
            }
            if (request.PartOfId is { } whole && !await db.Links.AnyAsync(l => l.SourceId == whole && l.TargetId == memory.Id)) await links.Link(actor, whole, memory.Id, "part");
            if (request.ContinuesId is { } previous) await links.Link(actor, previous, memory.Id, "continuation");
            return new WriteResult(memory.Id, memory.Version, created, partIds);
        });
    }

    private async Task<(Memory, bool Created)> FindOrAdd(Actor actor, Subtopic subtopic, string content, bool external)
    {
        if (await db.Memories.FirstOrDefaultAsync(m => m.SubtopicId == subtopic.Id && m.Content == content && m.DeletedAt == null) is { } existing) return (existing, false);
        var now = time.GetUtcNow();
        var memory = new Memory { WorkspaceId = subtopic.WorkspaceId, SubtopicId = subtopic.Id, Content = content, External = external, CreatedBy = actor.UserId, CreatedAt = now, UpdatedBy = actor.UserId, UpdatedVia = actor.ClientId, UpdatedAt = now };
        db.Memories.Add(memory);
        await db.SaveChangesAsync();
        Audit(actor, memory, "created");
        return (memory, true);
    }

    /// <summary>RN-11, RN-13 e RN-26. Agentes nunca removem a marca external.</summary>
    public async Task<UpdateResult> Update(Actor actor, long id, int expectedVersion, string content, bool? external = null)
    {
        actor.Require(Actor.Write);
        var text = TextRules.Content(content);
        return await db.InTransaction(async () =>
        {
            var memory = await Locked(actor, id, expectedVersion);
            var mark = actor.IsPanel ? external ?? memory.External : memory.External || external == true;
            return await Replace(actor, memory, text, mark, "updated");
        });
    }

    /// <summary>RN-25: reverter cria uma versão nova com o conteúdo antigo.</summary>
    public async Task<UpdateResult> Revert(Actor actor, long id, int expectedVersion, int toVersion)
    {
        actor.RequirePanel();
        return await db.InTransaction(async () =>
        {
            var memory = await Locked(actor, id, expectedVersion);
            var old = await db.Versions.FirstOrDefaultAsync(v => v.MemoryId == id && v.Version == toVersion) ?? throw DomainException.NotFound();
            return await Replace(actor, memory, old.Content, old.External || memory.External, "reverted");
        });
    }

    private async Task<Memory> Locked(Actor actor, long id, int expectedVersion)
    {
        var memory = await access.Memory(actor, id, forUpdate: true);
        return memory.Version == expectedVersion ? memory : throw DomainException.Conflict(new { memory.Id, memory.Version, memory.Content, memory.External });
    }

    private async Task<UpdateResult> Replace(Actor actor, Memory memory, string content, bool external, string action)
    {
        if (memory.Content == content && memory.External == external) return new(memory.Id, memory.Version);
        await RequireUnique(memory.SubtopicId, content, memory.Id);
        db.Versions.Add(new MemoryVersion { MemoryId = memory.Id, Version = memory.Version, Content = memory.Content, External = memory.External, WrittenAt = memory.UpdatedAt, WrittenBy = memory.UpdatedBy, WrittenVia = memory.UpdatedVia });
        (memory.Content, memory.External, memory.Version) = (content, external, memory.Version + 1);
        (memory.UpdatedAt, memory.UpdatedBy, memory.UpdatedVia) = (time.GetUtcNow(), actor.UserId, actor.ClientId);
        Audit(actor, memory, action);
        return new(memory.Id, memory.Version);
    }

    private async Task RequireUnique(long subtopicId, string content, long id)
    {
        var other = await db.Memories.FirstOrDefaultAsync(m => m.SubtopicId == subtopicId && m.Content == content && m.DeletedAt == null && m.Id != id);
        if (other is not null) throw new DomainException("duplicate", $"Já existe a memória #{other.Id} idêntica nesse subtópico. Use a existente.", new { other.Id });
    }

    public async Task<UpdateResult> Move(Actor actor, long id, long subtopicId)
    {
        actor.RequirePanel();
        return await db.InTransaction(async () =>
        {
            var memory = await access.Memory(actor, id, forUpdate: true);
            await access.RequireAdmin(actor, memory.WorkspaceId);
            var target = await access.Node<Subtopic>(actor, subtopicId);
            if (target.WorkspaceId != memory.WorkspaceId) throw DomainException.Validation("Só é possível mover dentro do mesmo workspace.");
            await RequireUnique(subtopicId, memory.Content, id);
            memory.SubtopicId = subtopicId;
            Audit(actor, memory, "moved");
            return new UpdateResult(memory.Id, memory.Version);
        });
    }

    /// <summary>RN-22 e RN-27: vai para a lixeira; ligações ficam ocultas.</summary>
    public async Task<DeleteResult> Delete(Actor actor, long id, int expectedVersion)
    {
        actor.Require(Actor.Delete);
        return await db.InTransaction(async () =>
        {
            var memory = await Locked(actor, id, expectedVersion);
            if (memory.CreatedBy != actor.UserId) await access.RequireAdmin(actor, memory.WorkspaceId);
            var affected = await db.Links.CountAsync(l => l.SourceId == id || l.TargetId == id);
            (memory.DeletedAt, memory.DeletedBy) = (time.GetUtcNow(), actor.UserId);
            Audit(actor, memory, "deleted");
            return new DeleteResult(id, memory.DeletedAt.Value + TrashRetention, affected);
        });
    }

    public async Task<List<TrashItem>> Trash(Actor actor, long workspaceId)
    {
        actor.RequirePanel();
        await access.RequireAdmin(actor, workspaceId); // RN-28
        var rows = await (from m in db.Memories
                          join u in db.Users on m.DeletedBy equals u.Id
                          where m.WorkspaceId == workspaceId && m.DeletedAt != null
                          orderby m.DeletedAt descending
                          select new { m.Id, m.Content, m.SubtopicId, m.DeletedAt, u.DisplayName }).ToListAsync();
        return rows.Select(r => new TrashItem(r.Id, r.Content, r.SubtopicId, r.DeletedAt!.Value, r.DisplayName, r.DeletedAt.Value + TrashRetention)).ToList();
    }

    public async Task<UpdateResult> Restore(Actor actor, long id)
    {
        actor.RequirePanel();
        return await db.InTransaction(async () =>
        {
            var memory = await access.Memory(actor, id, deleted: true, forUpdate: true);
            await access.RequireAdmin(actor, memory.WorkspaceId);
            await RequireUnique(memory.SubtopicId, memory.Content, id); // RN-32
            (memory.DeletedAt, memory.DeletedBy) = (null, null);
            Audit(actor, memory, "restored");
            return new UpdateResult(memory.Id, memory.Version);
        });
    }

    /// <summary>RN-30: expurgo antecipado, só de item que já está na lixeira.</summary>
    public async Task<bool> Purge(Actor actor, long id)
    {
        actor.RequirePanel();
        return await db.InTransaction(async () =>
        {
            var memory = await access.Memory(actor, id, deleted: true, forUpdate: true);
            await access.RequireAdmin(actor, memory.WorkspaceId);
            db.Memories.Remove(memory); // versões e ligações caem por cascade
            Audit(actor, memory, "purged");
            return true;
        });
    }

    /// <summary>RN-29 e RN-31: rotina automática; sobra só o evento, sem conteúdo.</summary>
    public async Task<int> PurgeExpired()
    {
        var limit = time.GetUtcNow() - TrashRetention;
        return await db.InTransaction(async () =>
        {
            var expired = await db.Memories.Where(m => m.DeletedAt != null && m.DeletedAt <= limit).ToListAsync();
            foreach (var memory in expired)
            {
                db.Memories.Remove(memory);
                Audit(null, memory, "purged");
            }
            return expired.Count;
        });
    }

    private void Audit(Actor? actor, Memory memory, string action) => db.Events.Add(new AuditEvent
    {
        WorkspaceId = memory.WorkspaceId, Entity = "memory", EntityId = memory.Id, Action = action, Version = memory.Version, ActorId = actor?.UserId, ClientId = actor?.ClientId, CreatedAt = time.GetUtcNow(),
    });
}
