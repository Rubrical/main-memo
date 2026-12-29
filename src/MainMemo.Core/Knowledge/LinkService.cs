using MainMemo.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace MainMemo.Core.Knowledge;

/// <summary>Ligações do grafo. Ligar e desligar não muda a versão das memórias (RN-21).</summary>
public class LinkService(MemoDb db, WorkspaceAccess access, AuditTrail audit, TimeProvider time)
{
    public const int MaxParts = 50;

    /// <summary>Liga a origem ao alvo. Repetir o mesmo par atualiza o tipo e a posição.</summary>
    public async Task<LinkInfo> Link(Actor actor, long sourceId, long targetId, string kind, int? position = null)
    {
        actor.Require(Permissions.Write);

        if (kind is not (LinkKind.Part or LinkKind.Continuation))
        {
            throw DomainException.Validation("O tipo da ligação é 'part' ou 'continuation'.");
        }

        if (sourceId == targetId)
        {
            throw new DomainException(ErrorCodes.Cycle, "Uma memória não se liga a ela mesma.");
        }

        return await db.InTransaction(async () =>
        {
            var workspaceId = await RequireSameWorkspace(actor, sourceId, targetId);
            await LockGraph(workspaceId);

            var link = await Find(sourceId, targetId);
            if (link is not null && IsUnchanged(link, kind, position)) return ToInfo(link);

            await RequireNoCycle(sourceId, targetId);
            if (link?.Kind != kind) await RequireRoom(sourceId, targetId, kind);

            var order = position ?? (kind == LinkKind.Part ? await NextPosition(sourceId) : 0);
            if (link is null)
            {
                link = NewLink(actor, workspaceId, sourceId, targetId, kind);
                db.Links.Add(link);
            }

            link.Kind = kind;
            link.Position = order;

            audit.Link(actor, workspaceId, sourceId, targetId, "linked");
            return ToInfo(link);
        });
    }

    public async Task Unlink(Actor actor, long sourceId, long targetId)
    {
        actor.Require(Permissions.Write);

        await db.InTransaction(async () =>
        {
            var source = await access.FindMemory(actor, sourceId);
            var link = await Find(sourceId, targetId) ?? throw DomainException.NotFound();

            db.Links.Remove(link);
            audit.Link(actor, source.WorkspaceId, sourceId, targetId, "unlinked");
            return link;
        });
    }

    public Task<bool> Exists(long sourceId, long targetId) =>
        db.Links.AnyAsync(link => link.SourceId == sourceId && link.TargetId == targetId);

    private Task<MemoryLink?> Find(long sourceId, long targetId) =>
        db.Links.FirstOrDefaultAsync(link => link.SourceId == sourceId && link.TargetId == targetId);

    /// <summary>RN-16: as duas memórias precisam ser do mesmo workspace.</summary>
    private async Task<long> RequireSameWorkspace(Actor actor, long sourceId, long targetId)
    {
        var source = await access.FindMemory(actor, sourceId);
        var target = await access.FindMemory(actor, targetId);

        if (source.WorkspaceId != target.WorkspaceId)
        {
            throw DomainException.Validation("As memórias são de workspaces diferentes.");
        }

        return source.WorkspaceId;
    }

    /// <summary>RN-17: trava por workspace, para duas ligações simultâneas não fecharem um ciclo juntas.</summary>
    private async Task LockGraph(long workspaceId)
    {
        await db.Database.ExecuteSqlAsync($"select pg_advisory_xact_lock({workspaceId})");
        await db.SaveChangesAsync();
    }

    private async Task RequireNoCycle(long sourceId, long targetId)
    {
        if (!await db.WouldCreateCycle(sourceId, targetId)) return;

        throw new DomainException(ErrorCodes.Cycle, "A ligação fecharia um ciclo. Reavalie o sentido.");
    }

    /// <summary>RN-18 e RN-19: uma continuação por memória e no máximo 50 partes.</summary>
    private async Task RequireRoom(long sourceId, long targetId, string kind)
    {
        if (kind == LinkKind.Continuation)
        {
            var taken = await db.Links.AnyAsync(link =>
                link.Kind == LinkKind.Continuation && (link.SourceId == sourceId || link.TargetId == targetId));

            if (taken)
            {
                throw new DomainException(
                    ErrorCodes.AlreadyContinued,
                    "A origem já tem continuação, ou o alvo já continua outra. Continue a partir da última.");
            }

            return;
        }

        var parts = await db.Links.CountAsync(link => link.Kind == LinkKind.Part && link.SourceId == sourceId);
        if (parts >= MaxParts) throw DomainException.LimitExceeded($"Uma memória tem no máximo {MaxParts} partes.");
    }

    private async Task<int> NextPosition(long sourceId)
    {
        var last = await db.Links
            .Where(link => link.SourceId == sourceId && link.Kind == LinkKind.Part)
            .MaxAsync(link => (int?)link.Position);

        return (last ?? 0) + 1;
    }

    private static bool IsUnchanged(MemoryLink link, string kind, int? position) =>
        link.Kind == kind && (position is null || position == link.Position);

    private MemoryLink NewLink(Actor actor, long workspaceId, long sourceId, long targetId, string kind) => new()
    {
        WorkspaceId = workspaceId,
        SourceId = sourceId,
        TargetId = targetId,
        Kind = kind,
        CreatedBy = actor.UserId,
        CreatedVia = actor.ClientId,
        CreatedAt = time.GetUtcNow(),
    };

    private static LinkInfo ToInfo(MemoryLink link) => new(link.SourceId, link.TargetId, link.Kind, link.Position);
}
