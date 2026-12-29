namespace MainMemo.Core.Knowledge;

public record IndexArea(long Id, string Name, string? Description, int Memories, List<IndexTopic> Topics);
