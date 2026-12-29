namespace MainMemo.Core.Data;

public class AuditEvent
{
    public long Id { get; set; }
    public long WorkspaceId { get; set; }
    public required string Entity { get; set; }
    public long EntityId { get; set; }
    public required string Action { get; set; }
    public int? Version { get; set; }
    public long? RelatedId { get; set; }
    public long? ActorId { get; set; }
    public long? ClientId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
