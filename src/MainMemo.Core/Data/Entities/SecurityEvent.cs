namespace MainMemo.Core.Data;

public class SecurityEvent
{
    public long Id { get; set; }
    public long? ClientId { get; set; }
    public required string Kind { get; set; }
    public string Detail { get; set; } = "{}";
    public DateTimeOffset CreatedAt { get; set; }
}
