namespace MainMemo.Core.Knowledge;

public record SubtopicPage(string Notice, Place Place, List<SubtopicMemory> Memories, long? NextCursor);
