using MainMemo.Core.Data;

namespace MainMemo.Core.Clients;

public record ClientSummary(
    long Id,
    string Name,
    string Transport,
    string TokenPrefix,
    string[] Permissions,
    string Status,
    string? BoundClientName,
    string? BlockedReason,
    DateTimeOffset? LastUsedAt,
    DateTimeOffset CreatedAt)
{
    public static ClientSummary From(ApiClient client) => new(
        client.Id,
        client.Name,
        client.Transport,
        client.TokenPrefix,
        client.Permissions,
        client.Status,
        client.BoundClientName,
        client.BlockedReason,
        client.LastUsedAt,
        client.CreatedAt);
}
