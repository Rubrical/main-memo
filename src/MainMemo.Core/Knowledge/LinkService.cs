using MainMemo.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace MainMemo.Core.Knowledge;

public class LinkService(MemoDb db, Access access, TimeProvider time)
{
    public const int MaxParts = 50;

    /// <summary>Liga source a target. Repetir o mesmo par atualiza tipo e posição. Ligar não muda versão (RN-21).</summary>
    public async Task<LinkInfo> Link(Actor actor, long sourceId, long targetId, string kind, int? position = null)
    {
        actor.Require(Actor.Write);
        if (kind is not ("part" or "continuation")) throw DomainException.Validation("O tipo da ligação é 'part' ou 'continuation'.");
        if (sourceId == targetId) throw new DomainException("cycle", "Uma memória não se liga a ela mesma.");
        return await db.InTransaction(async () =>
        {
            var source = await access.Memory(actor, sourceId);
            var target = await access.Memory(actor, targetId);
            if (source.WorkspaceId != target.WorkspaceId) throw DomainException.Validation("As memórias são de workspaces diferentes."); // RN-16
            await db.Database.ExecuteSqlAsync($"select pg_advisory_xact_lock({source.WorkspaceId})"); // RN-17
            await db.SaveChangesAsync();
            var link = await db.Links.FirstOrDefaultAsync(l => l.SourceId == sourceId && l.TargetId == targetId);
            if (link is not null && link.Kind == kind && (position is null || position == link.Position)) return Info(link);
            if (await CreatesCycle(sourceId, targetId)) throw new DomainException("cycle", "A ligação fecharia um ciclo. Reavalie o sentido.");
            if (link?.Kind != kind) await CheckLimits(sourceId, targetId, kind);
            var order = position ?? (kind == "part" ? await NextPosition(sourceId) : 0);
            if (link is null)
                db.Links.Add(link = new MemoryLink { WorkspaceId = source.WorkspaceId, SourceId = sourceId, TargetId = targetId, Kind = kind, CreatedBy = actor.UserId, CreatedVia = actor.ClientId, CreatedAt = time.GetUtcNow() });
            (link.Kind, link.Position) = (kind, order);
            Audit(actor, source.WorkspaceId, sourceId, targetId, "linked");
            return Info(link);
        });
    }

    public async Task<bool> Unlink(Actor actor, long sourceId, long targetId)
    {
        actor.Require(Actor.Write);
        return await db.InTransaction(async () =>
        {
            var source = await access.Memory(actor, sourceId);
            var link = await db.Links.FirstOrDefaultAsync(l => l.SourceId == sourceId && l.TargetId == targetId) ?? throw DomainException.NotFound();
            db.Links.Remove(link);
            Audit(actor, source.WorkspaceId, sourceId, targetId, "unlinked");
            return true;
        });
    }

    private async Task<bool> CreatesCycle(long sourceId, long targetId) => (await db.Database.SqlQuery<bool>($"""
        with recursive walk(id) as (
          select {targetId}::bigint
          union
          select l.target_id from memory_link l join walk w on l.source_id = w.id
        )
        select exists (select 1 from walk where id = {sourceId}) as "Value"
        """).ToListAsync())[0];

    /// <summary>RN-18 e RN-19.</summary>
    private async Task CheckLimits(long sourceId, long targetId, string kind)
    {
        if (kind == "continuation" && await db.Links.AnyAsync(l => l.Kind == "continuation" && (l.SourceId == sourceId || l.TargetId == targetId)))
            throw new DomainException("already_continued", "A origem já tem continuação, ou o alvo já continua outra. Continue a partir da última da sequência.");
        if (kind == "part" && await db.Links.CountAsync(l => l.Kind == "part" && l.SourceId == sourceId) >= MaxParts)
            throw new DomainException("limit_exceeded", $"Uma memória tem no máximo {MaxParts} partes.");
    }

    private async Task<int> NextPosition(long sourceId) => (await db.Links.Where(l => l.SourceId == sourceId && l.Kind == "part").MaxAsync(l => (int?)l.Position) ?? 0) + 1;

    private static LinkInfo Info(MemoryLink l) => new(l.SourceId, l.TargetId, l.Kind, l.Position);

    private void Audit(Actor actor, long workspaceId, long id, long relatedId, string action) => db.Events.Add(new AuditEvent
    {
        WorkspaceId = workspaceId, Entity = "memory", EntityId = id, RelatedId = relatedId, Action = action, ActorId = actor.UserId, ClientId = actor.ClientId, CreatedAt = time.GetUtcNow(),
    });
}
