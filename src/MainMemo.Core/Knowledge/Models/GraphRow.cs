namespace MainMemo.Core.Knowledge;

/// <summary>Linha devolvida pela consulta do grafo.</summary>
public record GraphRow
{
    public long Id { get; init; }
    public int Depth { get; init; }
    public long? FromId { get; init; }
    public string? Kind { get; init; }
    public required string Content { get; init; }
    public bool External { get; init; }
    public int Version { get; init; }
}
