namespace MainMemo.Core.Data;

public class MemoryLink
{
    public long WorkspaceId { get; set; }
    public long SourceId { get; set; }
    public long TargetId { get; set; }
    public required string Kind { get; set; }
    public int Position { get; set; }
    public long CreatedBy { get; set; }
    public long? CreatedVia { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
