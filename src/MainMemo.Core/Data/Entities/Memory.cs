namespace MainMemo.Core.Data;

public class Memory
{
    public long Id { get; set; }
    public long WorkspaceId { get; set; }
    public long SubtopicId { get; set; }
    public required string Content { get; set; }
    public bool External { get; set; }
    public int Version { get; set; } = 1;
    public long CreatedBy { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public long UpdatedBy { get; set; }
    public long? UpdatedVia { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
    public long? DeletedBy { get; set; }
}
