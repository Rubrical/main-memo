using MainMemo.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace MainMemo.Core.Knowledge;

/// <summary>Busca textual da seção 6: conteúdo e nomes de área, tópico e subtópico.</summary>
public static class SearchQueries
{
    public static Task<List<SearchHit>> SearchMemories(this MemoDb db, long[] workspaces, string query, int limit) =>
        db.Database.SqlQuery<SearchHit>($"""
            with q as (
              select replace((plainto_tsquery('portuguese', {query}))::text, '&', '|')::tsquery
                  || replace((plainto_tsquery('portuguese', f_normalize({query})))::text, '&', '|')::tsquery as ts
            ), place as (
              select s.id, a.name as area, t.name as topic, s.name as subtopic,
                     ts_rank(
                       to_tsvector('portuguese', concat_ws(' ', a.name, t.name, s.name))
                       || to_tsvector('portuguese', f_normalize(concat_ws(' ', a.name, t.name, s.name))),
                       q.ts) as rank
                from subtopic s
                join topic t on t.id = s.topic_id
                join area a on a.id = t.area_id, q
               where s.workspace_id = any({workspaces})
            ), hit as (
              select m.id from memory m, q
               where m.workspace_id = any({workspaces}) and m.deleted_at is null and m.search_vector @@ q.ts
              union
              select m.id from memory m join place p on p.id = m.subtopic_id
               where p.rank > 0 and m.deleted_at is null
            )
            select m.id "Id", p.area "Area", p.topic "Topic", p.subtopic "Subtopic", m.subtopic_id "SubtopicId",
                   m.content "Content", m.external "External", m.version "Version", m.updated_at "UpdatedAt",
                   (select count(*)
                      from memory_link l
                      join memory c on c.id = l.target_id and c.deleted_at is null
                     where l.source_id = m.id and l.kind = 'part') as "Parts"
              from hit h
              join memory m on m.id = h.id
              join place p on p.id = m.subtopic_id, q
             order by ts_rank(m.search_vector, q.ts) + p.rank desc, m.updated_at desc
             limit {limit}
            """).ToListAsync();
}
