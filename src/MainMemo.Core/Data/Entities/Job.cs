namespace MainMemo.Core.Data;

public class Job
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public required string Kind { get; set; }
    public required string Title { get; set; }
    public string? Body { get; set; }
    public required string Status { get; set; }
    public DateTimeOffset? DueAt { get; set; }
    public string? TimeZone { get; set; }
    public string Recurrence { get; set; } = "none";
    public DateTime? AnchorLocal { get; set; }
    public int Attempts { get; set; }
    public DateTimeOffset? SendingSince { get; set; }
    public DateTimeOffset? LastSentAt { get; set; }
    public string? LastError { get; set; }
    public string? Result { get; set; }
    public int Version { get; set; } = 1;
    public long? CreatedVia { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
}
