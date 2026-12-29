using System.Text.Json;
using MainMemo.Core.Data;

namespace MainMemo.Core.Clients;

public class SecurityLog(MemoDb db, TimeProvider time)
{
    /// <summary>O detalhe nunca contém token nem URL.</summary>
    public void Record(long clientId, string kind, string? reason = null) => db.SecurityEvents.Add(new SecurityEvent
    {
        ClientId = clientId,
        Kind = kind,
        Detail = JsonSerializer.Serialize(new { reason }),
        CreatedAt = time.GetUtcNow(),
    });
}
