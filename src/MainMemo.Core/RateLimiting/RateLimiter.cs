using System.Collections.Concurrent;

namespace MainMemo.Core.RateLimiting;

/// <summary>TK-08: janela fixa de um minuto por chave.</summary>
public class RateLimiter(TimeProvider time)
{
    private const int MaxKeys = 10_000;
    private readonly ConcurrentDictionary<string, (long Minute, int Count)> hits = new();

    /// <summary>Conta mais um uso e diz se ainda está dentro do limite.</summary>
    public bool Allow(string key, int limitPerMinute)
    {
        var minute = time.GetUtcNow().ToUnixTimeSeconds() / 60;
        if (hits.Count > MaxKeys) hits.Clear();

        var entry = hits.AddOrUpdate(
            key,
            (minute, 1),
            (_, previous) => previous.Minute == minute ? (minute, previous.Count + 1) : (minute, 1));

        return entry.Count <= limitPerMinute;
    }
}
