namespace MainMemo.Core.Knowledge;

public record SearchHit
{
    public long Id { get; init; }
    public required string Area { get; init; }
    public required string Topic { get; init; }
    public required string Subtopic { get; init; }
    public long SubtopicId { get; init; }
    public required string Content { get; init; }
    public bool External { get; init; }
    public int Version { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }
    public long Parts { get; init; }
}
