namespace MainMemo.Core.Data;

public class MemoryVersion
{
    public long MemoryId { get; set; }
    public int Version { get; set; }
    public required string Content { get; set; }
    public bool External { get; set; }
    public DateTimeOffset WrittenAt { get; set; }
    public long WrittenBy { get; set; }
    public long? WrittenVia { get; set; }
}
