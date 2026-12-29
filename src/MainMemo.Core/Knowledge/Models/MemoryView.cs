namespace MainMemo.Core.Knowledge;

public record MemoryView(
    long Id,
    string Content,
    bool External,
    int Version,
    DateTimeOffset UpdatedAt,
    string UpdatedBy,
    string? UpdatedVia);
