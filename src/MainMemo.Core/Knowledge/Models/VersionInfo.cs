namespace MainMemo.Core.Knowledge;

public record VersionInfo(
    int Version,
    string Content,
    bool External,
    DateTimeOffset WrittenAt,
    string WrittenBy,
    string? WrittenVia);
