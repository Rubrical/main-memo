using MainMemo.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace MainMemo.Core.Knowledge;

/// <summary>Lixeira: listar, restaurar e expurgar. Só para admin do workspace (RN-28).</summary>
public class TrashService(MemoDb db, WorkspaceAccess access, AuditTrail audit, TimeProvider time)
{
    public static readonly TimeSpan Retention = TimeSpan.FromDays(7);

    public async Task<List<TrashItem>> List(Actor actor, long workspaceId)
    {
        actor.RequirePanel();
        await access.RequireAdmin(actor, workspaceId);

        var query =
            from memory in db.Memories
            join user in db.Users on memory.DeletedBy equals user.Id
            where memory.WorkspaceId == workspaceId && memory.DeletedAt != null
            orderby memory.DeletedAt descending
            select new { memory.Id, memory.Content, memory.SubtopicId, memory.DeletedAt, user.DisplayName };
        var rows = await query.ToListAsync();

        return rows
            .Select(row => new TrashItem(
                row.Id,
                row.Content,
                row.SubtopicId,
                row.DeletedAt!.Value,
                row.DisplayName,
                row.DeletedAt.Value + Retention))
            .ToList();
    }

    public async Task<UpdateResult> Restore(Actor actor, long id)
    {
        actor.RequirePanel();

        return await db.InTransaction(async () =>
        {
            var memory = await access.LockMemory(actor, id, inTrash: true);
            await access.RequireAdmin(actor, memory.WorkspaceId);
            await db.RequireUniqueContent(memory.SubtopicId, memory.Content, id); // RN-32

            memory.DeletedAt = null;
            memory.DeletedBy = null;

            audit.Memory(actor, memory, "restored");
            return new UpdateResult(memory.Id, memory.Version);
        });
    }

    /// <summary>RN-30: expurgo antecipado, só de item que já está na lixeira.</summary>
    public async Task Purge(Actor actor, long id)
    {
        actor.RequirePanel();

        await db.InTransaction(async () =>
        {
            var memory = await access.LockMemory(actor, id, inTrash: true);
            await access.RequireAdmin(actor, memory.WorkspaceId);

            Remove(actor, memory);
            return memory;
        });
    }

    /// <summary>RN-29: rotina automática.</summary>
    public async Task<int> PurgeExpired()
    {
        var limit = time.GetUtcNow() - Retention;

        return await db.InTransaction(async () =>
        {
            var expired = await db.Memories
                .Where(memory => memory.DeletedAt != null && memory.DeletedAt <= limit)
                .ToListAsync();

            foreach (var memory in expired)
            {
                Remove(actor: null, memory);
            }

            return expired.Count;
        });
    }

    /// <summary>RN-31: versões e ligações caem por cascade; sobra só o evento, sem conteúdo.</summary>
    private void Remove(Actor? actor, Memory memory)
    {
        db.Memories.Remove(memory);
        audit.Memory(actor, memory, "purged");
    }
}
