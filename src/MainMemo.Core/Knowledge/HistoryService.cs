using MainMemo.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace MainMemo.Core.Knowledge;

/// <summary>Versões e eventos de uma memória.</summary>
public class HistoryService(MemoDb db, WorkspaceAccess access)
{
    public async Task<History> Of(Actor actor, long memoryId)
    {
        actor.Require(Permissions.Read);
        var memory = await access.FindMemory(actor, memoryId);

        var versions = await db.Versions.Where(version => version.MemoryId == memoryId).ToListAsync();
        versions.Add(Current(memory));

        var events = await db.Events
            .Where(e => e.Entity == "memory" && e.EntityId == memoryId)
            .OrderBy(e => e.Id)
            .ToListAsync();

        var users = await UserNames(versions.Select(v => v.WrittenBy).Concat(events.Select(e => e.ActorId ?? 0)));
        var clients = await ClientNames(versions.Select(v => v.WrittenVia).Concat(events.Select(e => e.ClientId)));

        string? ClientName(long? id) => id is { } client ? clients.GetValueOrDefault(client) : null;

        return new History(
            Notice.Data,
            memoryId,
            versions
                .OrderByDescending(v => v.Version)
                .Select(v => new VersionInfo(
                    v.Version,
                    v.Content,
                    v.External,
                    v.WrittenAt,
                    users.GetValueOrDefault(v.WrittenBy, "?"),
                    ClientName(v.WrittenVia)))
                .ToList(),
            events
                .Select(e => new EventInfo(
                    e.Action,
                    e.Version,
                    e.RelatedId,
                    e.ActorId is { } actorId ? users.GetValueOrDefault(actorId) : null,
                    ClientName(e.ClientId),
                    e.CreatedAt))
                .ToList());
    }

    private static MemoryVersion Current(Memory memory) => new()
    {
        MemoryId = memory.Id,
        Version = memory.Version,
        Content = memory.Content,
        External = memory.External,
        WrittenAt = memory.UpdatedAt,
        WrittenBy = memory.UpdatedBy,
        WrittenVia = memory.UpdatedVia,
    };

    private Task<Dictionary<long, string>> UserNames(IEnumerable<long> ids)
    {
        var wanted = ids.Distinct().ToList();

        return db.Users
            .Where(user => wanted.Contains(user.Id))
            .ToDictionaryAsync(user => user.Id, user => user.DisplayName);
    }

    private Task<Dictionary<long, string>> ClientNames(IEnumerable<long?> ids)
    {
        var wanted = ids.OfType<long>().Distinct().ToList();

        return db.Clients
            .Where(client => wanted.Contains(client.Id))
            .ToDictionaryAsync(client => client.Id, client => client.Name);
    }
}
