namespace MainMemo.Core.Data;

public class Workspace
{
    public long Id { get; set; }
    public required string Kind { get; set; }
    public required string Name { get; set; }
    public long CreatedBy { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
