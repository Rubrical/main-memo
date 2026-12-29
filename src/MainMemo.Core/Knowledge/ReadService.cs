using MainMemo.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace MainMemo.Core.Knowledge;

/// <summary>Leitura de uma memória e de um subtópico. Toda leitura leva o aviso da RN-14.</summary>
public class ReadService(MemoDb db, WorkspaceAccess access)
{
    public const int GraphLimit = 50;
    public const int PageSize = 20;
    public const int PreviewLength = 120;

    public async Task<ReadResult> Read(Actor actor, long id, int depth = 1)
    {
        actor.Require(Permissions.Read);
        if (depth is < 0 or > 2) throw DomainException.Validation("depth vai de 0 a 2.");

        var memory = await access.FindMemory(actor, id);

        // RN-23: pede uma linha a mais para saber se passou do teto.
        var rows = await db.ReadGraph(id, memory.WorkspaceId, depth, limit: GraphLimit + 1);
        var parents = await Parents(id);

        return new ReadResult(
            Notice.Data,
            await access.PlaceOf(memory.SubtopicId),
            await ToView(memory),
            ToRelated(rows, rootId: id),
            parents.Where(parent => parent.Kind == LinkKind.Part).Select(parent => parent.Preview).ToList(),
            parents.Where(parent => parent.Kind == LinkKind.Continuation).Select(parent => parent.Preview).FirstOrDefault(),
            Truncated: rows.Count > GraphLimit);
    }

    public async Task<SubtopicPage> Subtopic(Actor actor, long subtopicId, long? cursor = null)
    {
        actor.Require(Permissions.Read);
        var subtopic = await access.FindNode<Subtopic>(actor, subtopicId);

        var found = await db.Memories
            .Where(m => m.SubtopicId == subtopic.Id && m.DeletedAt == null && m.Id > (cursor ?? 0))
            .OrderBy(m => m.Id)
            .Take(PageSize + 1)
            .ToListAsync();

        var page = found.Take(PageSize).ToList();
        var links = await LinksAmong(page.Select(memory => memory.Id).ToList());

        var memories = page
            .Select(memory => new SubtopicMemory(
                memory.Id,
                memory.Content,
                memory.External,
                memory.Version,
                memory.UpdatedAt,
                links.Where(link => link.SourceId == memory.Id || link.TargetId == memory.Id).ToList()))
            .ToList();

        var nextCursor = found.Count > PageSize ? page[^1].Id : (long?)null;
        return new SubtopicPage(Notice.Data, await access.PlaceOf(subtopicId), memories, nextCursor);
    }

    private static List<Related> ToRelated(List<GraphRow> rows, long rootId) =>
        rows
            .Where(row => row.Id != rootId)
            .Take(GraphLimit - 1)
            .Select(row => new Related(
                row.Id, row.Kind!, row.FromId!.Value, row.Depth, row.Content, row.Version, row.External))
            .ToList();

    private async Task<MemoryView> ToView(Memory memory)
    {
        var author = await db.Users
            .Where(user => user.Id == memory.UpdatedBy)
            .Select(user => user.DisplayName)
            .FirstAsync();
        var client = await db.Clients
            .Where(client => client.Id == memory.UpdatedVia)
            .Select(client => client.Name)
            .FirstOrDefaultAsync();

        return new MemoryView(
            memory.Id, memory.Content, memory.External, memory.Version, memory.UpdatedAt, author, client);
    }

    /// <summary>Quem agrega ou antecede a memória, sem expandir.</summary>
    private async Task<List<(string Kind, Preview Preview)>> Parents(long id)
    {
        var query =
            from link in db.Links
            join source in db.Memories on link.SourceId equals source.Id
            where link.TargetId == id && source.DeletedAt == null
            orderby source.Id
            select new { link.Kind, link.Position, source.Id, source.Content };
        var rows = await query.ToListAsync();

        return rows.Select(row => (row.Kind, new Preview(row.Id, Cut(row.Content), row.Position))).ToList();
    }

    private Task<List<LinkInfo>> LinksAmong(List<long> ids)
    {
        var query =
            from link in db.Links
            join source in db.Memories on link.SourceId equals source.Id
            join target in db.Memories on link.TargetId equals target.Id
            where (ids.Contains(link.SourceId) || ids.Contains(link.TargetId))
                && source.DeletedAt == null
                && target.DeletedAt == null
            orderby link.SourceId, link.Position
            select new LinkInfo(link.SourceId, link.TargetId, link.Kind, link.Position);

        return query.ToListAsync();
    }

    private static string Cut(string text)
    {
        if (TextRules.Length(text) <= PreviewLength) return text;

        return string.Concat(text.EnumerateRunes().Take(PreviewLength)) + "…";
    }
}
