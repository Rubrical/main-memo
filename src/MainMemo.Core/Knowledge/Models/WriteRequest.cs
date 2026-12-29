namespace MainMemo.Core.Knowledge;

public record WriteRequest(
    long SubtopicId,
    string Content,
    bool External = false,
    IReadOnlyList<string>? Parts = null,
    long? PartOfId = null,
    long? ContinuesId = null);
