namespace MainMemo.Core.Knowledge;

public record SubtopicMemory(
    long Id,
    string Content,
    bool External,
    int Version,
    DateTimeOffset UpdatedAt,
    List<LinkInfo> Links);
