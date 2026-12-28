using System.Buffers.Text;
using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using MainMemo.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace MainMemo.Core.Auth;

public static class Token
{
    /// <summary>TK-02: "mm_" e 32 bytes aleatórios em base64url.</summary>
    public static string New() => "mm_" + Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));

    /// <summary>TK-03: o banco guarda só o SHA-256.</summary>
    public static byte[] Hash(string token) => SHA256.HashData(Encoding.UTF8.GetBytes(token));
}

/// <summary>TK-06: clientes ficam em memória; token desconhecido é recusado sem tocar no banco.</summary>
public class ClientRegistry
{
    private volatile ConcurrentDictionary<string, ApiClient> byHash = new();
    private readonly ConcurrentDictionary<long, DateTimeOffset> used = new();

    public async Task Load(MemoDb db) =>
        byHash = new((await db.Clients.AsNoTracking().Where(c => c.Status != "revoked").ToListAsync()).ToDictionary(c => Convert.ToHexString(c.TokenHash)));

    public ApiClient? Find(string token) => byHash.GetValueOrDefault(Convert.ToHexString(Token.Hash(token)));

    public void Set(ApiClient client)
    {
        foreach (var (key, _) in byHash.Where(p => p.Value.Id == client.Id).ToList()) byHash.TryRemove(key, out _);
        if (client.Status != "revoked") byHash[Convert.ToHexString(client.TokenHash)] = client;
    }

    public void Touch(long clientId, DateTimeOffset at) => used[clientId] = at;

    /// <summary>TK-07: last_used_at gravado em lote.</summary>
    public async Task Flush(MemoDb db)
    {
        foreach (var id in used.Keys)
            if (used.TryRemove(id, out var at)) await db.Clients.Where(c => c.Id == id).ExecuteUpdateAsync(s => s.SetProperty(c => c.LastUsedAt, at));
    }
}

/// <summary>TK-08: janela fixa de um minuto por chave.</summary>
public class RateLimiter(TimeProvider time)
{
    private readonly ConcurrentDictionary<string, (long Window, int Count)> hits = new();
    private long Window => time.GetUtcNow().ToUnixTimeSeconds() / 60;

    public bool Allow(string key, int limit)
    {
        var window = Window;
        if (hits.Count > 10_000) hits.Clear();
        return hits.AddOrUpdate(key, (window, 1), (_, v) => v.Window == window ? (window, v.Count + 1) : (window, 1)).Count <= limit;
    }
}
