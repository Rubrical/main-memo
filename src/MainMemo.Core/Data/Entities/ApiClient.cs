namespace MainMemo.Core.Data;

public class ApiClient
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public required string Name { get; set; }
    public required string Transport { get; set; }
    public required byte[] TokenHash { get; set; }
    public required string TokenPrefix { get; set; }
    public required string[] Permissions { get; set; }
    public string Status { get; set; } = ClientStatus.Active;
    public string? BoundClientName { get; set; }
    public string[] BoundUaFamilies { get; set; } = [];
    public DateTimeOffset? BoundAt { get; set; }
    public string? BlockedReason { get; set; }
    public DateTimeOffset? LastUsedAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
