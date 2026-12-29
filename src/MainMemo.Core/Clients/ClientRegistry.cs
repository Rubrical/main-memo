using System.Collections.Concurrent;
using MainMemo.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace MainMemo.Core.Clients;

/// <summary>TK-06: clientes ficam em memória; um token desconhecido é recusado sem tocar no banco.</summary>
public class ClientRegistry
{
    private volatile ConcurrentDictionary<string, ApiClient> byHash = new();
    private readonly ConcurrentDictionary<long, DateTimeOffset> lastUse = new();

    public async Task Load(MemoDb db)
    {
        var clients = await db.Clients
            .AsNoTracking()
            .Where(client => client.Status != ClientStatus.Revoked)
            .Where(client => db.Users.Any(user => user.Id == client.UserId && user.DisabledAt == null))
            .ToListAsync();

        byHash = new(clients.ToDictionary(client => Key(client.TokenHash)));
    }

    public ApiClient? Find(string token) => byHash.GetValueOrDefault(Key(ApiToken.Hash(token)));

    /// <summary>Substitui a entrada do cliente; um cliente revogado sai do cache.</summary>
    public void Set(ApiClient client)
    {
        Remove(entry => entry.Id == client.Id);

        if (client.Status != ClientStatus.Revoked)
        {
            byHash[Key(client.TokenHash)] = client;
        }
    }

    public void RemoveUser(long userId) => Remove(entry => entry.UserId == userId);

    public void Touch(long clientId, DateTimeOffset at) => lastUse[clientId] = at;

    /// <summary>TK-07: last_used_at é gravado em lote.</summary>
    public async Task FlushLastUse(MemoDb db)
    {
        foreach (var id in lastUse.Keys)
        {
            if (!lastUse.TryRemove(id, out var at)) continue;

            await db.Clients
                .Where(client => client.Id == id)
                .ExecuteUpdateAsync(update => update.SetProperty(client => client.LastUsedAt, at));
        }
    }

    private void Remove(Func<ApiClient, bool> match)
    {
        foreach (var (key, _) in byHash.Where(pair => match(pair.Value)).ToList())
        {
            byHash.TryRemove(key, out _);
        }
    }

    private static string Key(byte[] hash) => Convert.ToHexString(hash);
}
