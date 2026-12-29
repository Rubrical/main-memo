namespace MainMemo.Core.Knowledge;

public record DeleteResult(long Id, DateTimeOffset PurgeAt, int AffectedLinks);
