namespace MainMemo.Core.Knowledge;

public record TrashItem(
    long Id,
    string Content,
    long SubtopicId,
    DateTimeOffset DeletedAt,
    string DeletedBy,
    DateTimeOffset PurgeAt);
