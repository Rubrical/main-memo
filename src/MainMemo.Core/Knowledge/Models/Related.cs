namespace MainMemo.Core.Knowledge;

public record Related(long Id, string Kind, long FromId, int Depth, string Content, int Version, bool External);
