using MainMemo.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace MainMemo.Core.Knowledge;

public static class UniqueContent
{
    /// <summary>Um subtópico não pode ter duas memórias ativas idênticas.</summary>
    public static async Task RequireUniqueContent(this MemoDb db, long subtopicId, string content, long memoryId)
    {
        var twin = await db.Memories.FirstOrDefaultAsync(memory =>
            memory.SubtopicId == subtopicId
            && memory.Content == content
            && memory.DeletedAt == null
            && memory.Id != memoryId);

        if (twin is null) return;

        throw DomainException.Duplicate(
            $"Já existe a memória #{twin.Id} idêntica nesse subtópico. Use a existente.",
            new { twin.Id });
    }
}
