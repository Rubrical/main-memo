namespace MainMemo.Core.Knowledge;

public record IndexTopic(long Id, string Name, string? Description, int Memories, List<IndexSubtopic> Subtopics);
