namespace MainMemo.Core.Knowledge;

public record EventInfo(
    string Action,
    int? Version,
    long? RelatedId,
    string? Actor,
    string? Client,
    DateTimeOffset At);
