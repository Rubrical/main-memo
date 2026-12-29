using MainMemo.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace MainMemo.Core.Knowledge;

/// <summary>Escrita de memórias: criar, editar, reverter, mover e excluir.</summary>
public class MemoryService(MemoDb db, WorkspaceAccess access, LinkService links, AuditTrail audit, TimeProvider time)
{
    public const int MaxPartsPerWrite = 20;

    /// <summary>RN-10 e RN-20: tudo ou nada; conteúdo idêntico no subtópico devolve o existente.</summary>
    public async Task<WriteResult> Write(Actor actor, WriteRequest request)
    {
        actor.Require(Permissions.Write);

        var content = TextRules.Content(request.Content);
        var parts = ValidateParts(request.Parts);

        return await db.InTransaction(async () =>
        {
            var subtopic = await access.FindNode<Subtopic>(actor, request.SubtopicId);
            var (memory, created) = await FindOrAdd(actor, subtopic, content, request.External);

            var partIds = new List<long>();
            foreach (var text in parts)
            {
                var (part, _) = await FindOrAdd(actor, subtopic, text, request.External);
                partIds.Add(part.Id);
                await AttachPart(actor, memory.Id, part.Id);
            }

            if (request.PartOfId is { } whole)
            {
                await AttachPart(actor, whole, memory.Id);
            }

            if (request.ContinuesId is { } previous)
            {
                await links.Link(actor, previous, memory.Id, LinkKind.Continuation);
            }

            return new WriteResult(memory.Id, memory.Version, created, partIds);
        });
    }

    /// <summary>RN-11, RN-13 e RN-26. Agentes nunca removem a marca de conteúdo externo.</summary>
    public async Task<UpdateResult> Update(Actor actor, long id, int expectedVersion, string content, bool? external = null)
    {
        actor.Require(Permissions.Write);
        var text = TextRules.Content(content);

        return await db.InTransaction(async () =>
        {
            var memory = await LockVersion(actor, id, expectedVersion);
            var mark = actor.IsPanel
                ? external ?? memory.External
                : memory.External || external == true;

            return await Replace(actor, memory, text, mark, "updated");
        });
    }

    /// <summary>RN-25: reverter cria uma versão nova com o conteúdo antigo.</summary>
    public async Task<UpdateResult> Revert(Actor actor, long id, int expectedVersion, int toVersion)
    {
        actor.RequirePanel();

        return await db.InTransaction(async () =>
        {
            var memory = await LockVersion(actor, id, expectedVersion);

            var old = await db.Versions.FirstOrDefaultAsync(v => v.MemoryId == id && v.Version == toVersion)
                ?? throw DomainException.NotFound();

            return await Replace(actor, memory, old.Content, old.External || memory.External, "reverted");
        });
    }

    public async Task<UpdateResult> Move(Actor actor, long id, long subtopicId)
    {
        actor.RequirePanel();

        return await db.InTransaction(async () =>
        {
            var memory = await access.LockMemory(actor, id);
            await access.RequireAdmin(actor, memory.WorkspaceId);

            var target = await access.FindNode<Subtopic>(actor, subtopicId);
            if (target.WorkspaceId != memory.WorkspaceId)
            {
                throw DomainException.Validation("Só é possível mover dentro do mesmo workspace.");
            }

            await db.RequireUniqueContent(subtopicId, memory.Content, id);
            memory.SubtopicId = subtopicId;

            audit.Memory(actor, memory, "moved");
            return new UpdateResult(memory.Id, memory.Version);
        });
    }

    /// <summary>RN-22 e RN-27: vai para a lixeira; as ligações ficam ocultas.</summary>
    public async Task<DeleteResult> Delete(Actor actor, long id, int expectedVersion)
    {
        actor.Require(Permissions.Delete);

        return await db.InTransaction(async () =>
        {
            var memory = await LockVersion(actor, id, expectedVersion);
            if (memory.CreatedBy != actor.UserId) await access.RequireAdmin(actor, memory.WorkspaceId);

            var affected = await db.Links.CountAsync(link => link.SourceId == id || link.TargetId == id);
            memory.DeletedAt = time.GetUtcNow();
            memory.DeletedBy = actor.UserId;

            audit.Memory(actor, memory, "deleted");
            return new DeleteResult(id, memory.DeletedAt.Value + TrashService.Retention, affected);
        });
    }

    private static List<string> ValidateParts(IReadOnlyList<string>? parts)
    {
        if (parts?.Count > MaxPartsPerWrite)
        {
            throw DomainException.Validation($"Envie no máximo {MaxPartsPerWrite} partes por chamada.");
        }

        return (parts ?? []).Select(part => TextRules.Content(part, field: "conteúdo da parte")).ToList();
    }

    private async Task AttachPart(Actor actor, long wholeId, long partId)
    {
        if (await links.Exists(wholeId, partId)) return;

        await links.Link(actor, wholeId, partId, LinkKind.Part);
        await db.SaveChangesAsync();
    }

    private async Task<(Memory Memory, bool Created)> FindOrAdd(Actor actor, Subtopic subtopic, string content, bool external)
    {
        var existing = await db.Memories.FirstOrDefaultAsync(memory =>
            memory.SubtopicId == subtopic.Id && memory.Content == content && memory.DeletedAt == null);
        if (existing is not null) return (existing, false);

        var now = time.GetUtcNow();
        var memory = new Memory
        {
            WorkspaceId = subtopic.WorkspaceId,
            SubtopicId = subtopic.Id,
            Content = content,
            External = external,
            CreatedBy = actor.UserId,
            CreatedAt = now,
            UpdatedBy = actor.UserId,
            UpdatedVia = actor.ClientId,
            UpdatedAt = now,
        };

        db.Memories.Add(memory);
        await db.SaveChangesAsync();

        audit.Memory(actor, memory, "created");
        return (memory, true);
    }

    /// <summary>Trava a memória e confere se quem escreve leu a versão atual.</summary>
    private async Task<Memory> LockVersion(Actor actor, long id, int expectedVersion)
    {
        var memory = await access.LockMemory(actor, id);
        if (memory.Version == expectedVersion) return memory;

        throw DomainException.VersionConflict(new { memory.Id, memory.Version, memory.Content, memory.External });
    }

    private async Task<UpdateResult> Replace(Actor actor, Memory memory, string content, bool external, string action)
    {
        if (memory.Content == content && memory.External == external) return new(memory.Id, memory.Version);

        await db.RequireUniqueContent(memory.SubtopicId, content, memory.Id);
        Archive(memory);

        memory.Content = content;
        memory.External = external;
        memory.Version++;
        memory.UpdatedAt = time.GetUtcNow();
        memory.UpdatedBy = actor.UserId;
        memory.UpdatedVia = actor.ClientId;

        audit.Memory(actor, memory, action);
        return new(memory.Id, memory.Version);
    }

    /// <summary>RN-24: guarda o conteúdo que está sendo substituído.</summary>
    private void Archive(Memory memory) => db.Versions.Add(new MemoryVersion
    {
        MemoryId = memory.Id,
        Version = memory.Version,
        Content = memory.Content,
        External = memory.External,
        WrittenAt = memory.UpdatedAt,
        WrittenBy = memory.UpdatedBy,
        WrittenVia = memory.UpdatedVia,
    });
}
