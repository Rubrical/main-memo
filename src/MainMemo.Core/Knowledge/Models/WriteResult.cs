namespace MainMemo.Core.Knowledge;

public record WriteResult(long Id, int Version, bool Created, List<long> PartIds);
