using MainMemo.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace MainMemo.Core.Knowledge;

/// <summary>Leituras: grafo, subtópico, busca e histórico. Todas levam o aviso da RN-14.</summary>
public class ReadService(MemoDb db, Access access)
{
    public const int GraphLimit = 50, PageSize = 20, PreviewLength = 120;

    private record GraphRow
    {
        public long Id { get; init; }
        public int Depth { get; init; }
        public long? FromId { get; init; }
        public string? Kind { get; init; }
        public required string Content { get; init; }
        public bool External { get; init; }
        public int Version { get; init; }
    }

    public async Task<ReadResult> Read(Actor actor, long id, int depth = 1)
    {
        actor.Require(Actor.Read);
        if (depth is < 0 or > 2) throw DomainException.Validation("depth vai de 0 a 2.");
        var memory = await access.Memory(actor, id);
        long[] workspaces = [memory.WorkspaceId];
        var rows = await db.Database.SqlQuery<GraphRow>($"""
            with recursive g as (
              select m.id, 0 as depth, null::bigint as from_id, null::text as kind,
                     array[m.id] as visited, array[]::int[] as ord
                from memory m
               where m.id = {id} and m.workspace_id = any({workspaces}) and m.deleted_at is null
              union all
              select l.target_id, g.depth + (l.kind = 'part')::int, l.source_id, l.kind,
                     g.visited || l.target_id,
                     g.ord || case l.kind when 'continuation' then array[0, 0] else array[1, l.position] end
                from g
                join memory_link l on l.source_id = g.id
                join memory m on m.id = l.target_id and m.deleted_at is null
               where (l.kind = 'continuation' or g.depth < {depth})
                 and l.target_id <> all (g.visited)
            ), first_seen as (
              select distinct on (id) * from g order by id, ord
            )
            select f.id "Id", f.depth "Depth", f.from_id "FromId", f.kind "Kind", m.content "Content", m.external "External", m.version "Version"
              from first_seen f join memory m on m.id = f.id
             order by f.ord
             limit 51
            """).ToListAsync(); // RN-23
        var author = await db.Users.Where(u => u.Id == memory.UpdatedBy).Select(u => u.DisplayName).FirstAsync();
        var via = await db.Clients.Where(c => c.Id == memory.UpdatedVia).Select(c => c.Name).FirstOrDefaultAsync();
        var parents = await (from l in db.Links
                             join m in db.Memories on l.SourceId equals m.Id
                             where l.TargetId == id && m.DeletedAt == null
                             orderby m.Id
                             select new { l.Kind, l.Position, m.Id, m.Content }).ToListAsync();
        var previews = parents.Select(p => (p.Kind, Preview: new Preview(p.Id, Cut(p.Content), p.Position))).ToList();
        return new ReadResult(Notice.Data, await access.Place(memory.SubtopicId),
            new MemoryView(memory.Id, memory.Content, memory.External, memory.Version, memory.UpdatedAt, author, via),
            rows.Where(r => r.Id != id).Take(GraphLimit - 1).Select(r => new Related(r.Id, r.Kind!, r.FromId!.Value, r.Depth, r.Content, r.Version, r.External)).ToList(),
            previews.Where(p => p.Kind == "part").Select(p => p.Preview).ToList(),
            previews.Where(p => p.Kind == "continuation").Select(p => p.Preview).FirstOrDefault(),
            rows.Count > GraphLimit);
    }

    public async Task<SubtopicPage> Subtopic(Actor actor, long subtopicId, long? cursor = null)
    {
        actor.Require(Actor.Read);
        var subtopic = await access.Node<Subtopic>(actor, subtopicId);
        var memories = await db.Memories.Where(m => m.SubtopicId == subtopic.Id && m.DeletedAt == null && m.Id > (cursor ?? 0))
            .OrderBy(m => m.Id).Take(PageSize + 1).ToListAsync();
        var page = memories.Take(PageSize).ToList();
        var ids = page.Select(m => m.Id).ToList();
        var found = await (from l in db.Links
                           join s in db.Memories on l.SourceId equals s.Id
                           join t in db.Memories on l.TargetId equals t.Id
                           where (ids.Contains(l.SourceId) || ids.Contains(l.TargetId)) && s.DeletedAt == null && t.DeletedAt == null
                           orderby l.SourceId, l.Position
                           select new LinkInfo(l.SourceId, l.TargetId, l.Kind, l.Position)).ToListAsync();
        return new SubtopicPage(Notice.Data, await access.Place(subtopicId),
            page.Select(m => new SubtopicMemory(m.Id, m.Content, m.External, m.Version, m.UpdatedAt, found.Where(l => l.SourceId == m.Id || l.TargetId == m.Id).ToList())).ToList(),
            memories.Count > PageSize ? page[^1].Id : null);
    }

    public async Task<SearchResult> Search(Actor actor, string query, long? workspaceId = null, int limit = 10)
    {
        actor.Require(Actor.Read);
        if (string.IsNullOrWhiteSpace(query)) throw DomainException.Validation("Informe o que buscar.");
        if (workspaceId is { } one) await access.Role(actor, one);
        var workspaces = workspaceId is { } w ? [w] : await access.Ids(actor);
        var take = Math.Clamp(limit, 1, 20);
        var hits = await db.Database.SqlQuery<SearchHit>($"""
            with q as (
              select replace((plainto_tsquery('portuguese', {query}))::text, '&', '|')::tsquery
                  || replace((plainto_tsquery('portuguese', f_normalize({query})))::text, '&', '|')::tsquery as ts
            ), place as (
              select s.id, a.name as area, t.name as topic, s.name as subtopic,
                     ts_rank(to_tsvector('portuguese', concat_ws(' ', a.name, t.name, s.name))
                          || to_tsvector('portuguese', f_normalize(concat_ws(' ', a.name, t.name, s.name))), q.ts) as rank
                from subtopic s join topic t on t.id = s.topic_id join area a on a.id = t.area_id, q
               where s.workspace_id = any({workspaces})
            ), hit as (
              select m.id from memory m, q
               where m.workspace_id = any({workspaces}) and m.deleted_at is null and m.search_vector @@ q.ts
              union
              select m.id from memory m join place p on p.id = m.subtopic_id
               where p.rank > 0 and m.deleted_at is null
            )
            select m.id "Id", p.area "Area", p.topic "Topic", p.subtopic "Subtopic", m.subtopic_id "SubtopicId", m.content "Content",
                   m.external "External", m.version "Version", m.updated_at "UpdatedAt",
                   (select count(*) from memory_link l join memory c on c.id = l.target_id and c.deleted_at is null
                     where l.source_id = m.id and l.kind = 'part') as "Parts"
              from hit h join memory m on m.id = h.id join place p on p.id = m.subtopic_id, q
             order by ts_rank(m.search_vector, q.ts) + p.rank desc, m.updated_at desc
             limit {take}
            """).ToListAsync();
        return new SearchResult(Notice.Data, hits);
    }

    public async Task<History> History(Actor actor, long id)
    {
        actor.Require(Actor.Read);
        var memory = await access.Memory(actor, id);
        var users = await db.Users.Where(u => db.Members.Any(m => m.UserId == u.Id && m.WorkspaceId == memory.WorkspaceId)
            || db.Events.Any(e => e.ActorId == u.Id && e.Entity == "memory" && e.EntityId == id)).ToDictionaryAsync(u => u.Id, u => u.DisplayName);
        var clients = await db.Clients.Where(c => db.Events.Any(e => e.ClientId == c.Id && e.Entity == "memory" && e.EntityId == id)
            || c.Id == memory.UpdatedVia).ToDictionaryAsync(c => c.Id, c => c.Name);
        var old = await db.Versions.Where(v => v.MemoryId == id).ToListAsync();
        old.Add(new MemoryVersion { MemoryId = id, Version = memory.Version, Content = memory.Content, External = memory.External, WrittenAt = memory.UpdatedAt, WrittenBy = memory.UpdatedBy, WrittenVia = memory.UpdatedVia });
        var events = await db.Events.Where(e => e.Entity == "memory" && e.EntityId == id).OrderBy(e => e.Id).ToListAsync();
        string? Client(long? clientId) => clientId is { } c ? clients.GetValueOrDefault(c) : null;
        return new History(Notice.Data, id,
            old.OrderByDescending(v => v.Version).Select(v => new VersionInfo(v.Version, v.Content, v.External, v.WrittenAt, users.GetValueOrDefault(v.WrittenBy, "?"), Client(v.WrittenVia))).ToList(),
            events.Select(e => new EventInfo(e.Action, e.Version, e.RelatedId, e.ActorId is { } a ? users.GetValueOrDefault(a) : null, Client(e.ClientId), e.CreatedAt)).ToList());
    }

    private static string Cut(string text) => TextRules.Length(text) <= PreviewLength ? text : string.Concat(text.EnumerateRunes().Take(PreviewLength)) + "…";
}
