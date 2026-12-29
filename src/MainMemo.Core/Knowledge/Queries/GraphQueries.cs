using MainMemo.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace MainMemo.Core.Knowledge;

/// <summary>Consultas recursivas da seção 6, em SQL direto.</summary>
public static class GraphQueries
{
    /// <summary>Já existe caminho do alvo de volta para a origem? Se sim, a ligação fecharia um ciclo.</summary>
    public static async Task<bool> WouldCreateCycle(this MemoDb db, long sourceId, long targetId)
    {
        var answer = await db.Database.SqlQuery<bool>($"""
            with recursive walk(id) as (
              select {targetId}::bigint
              union
              select l.target_id from memory_link l join walk w on l.source_id = w.id
            )
            select exists (select 1 from walk where id = {sourceId}) as "Value"
            """).ToListAsync();

        return answer[0];
    }

    /// <summary>A memória, sua continuação e suas partes, já em ordem de leitura.</summary>
    public static Task<List<GraphRow>> ReadGraph(this MemoDb db, long memoryId, long workspaceId, int depth, int limit)
    {
        long[] workspaces = [workspaceId];

        return db.Database.SqlQuery<GraphRow>($"""
            with recursive g as (
              select m.id, 0 as depth, null::bigint as from_id, null::text as kind,
                     array[m.id] as visited, array[]::int[] as ord
                from memory m
               where m.id = {memoryId} and m.workspace_id = any({workspaces}) and m.deleted_at is null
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
            select f.id "Id", f.depth "Depth", f.from_id "FromId", f.kind "Kind",
                   m.content "Content", m.external "External", m.version "Version"
              from first_seen f join memory m on m.id = f.id
             order by f.ord
             limit {limit}
            """).ToListAsync();
    }
}
