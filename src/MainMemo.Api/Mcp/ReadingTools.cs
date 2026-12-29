using System.ComponentModel;
using MainMemo.Core;
using MainMemo.Core.Knowledge;
using ModelContextProtocol.Server;

namespace MainMemo.Api.Mcp;

[McpServerToolType]
public class ReadingTools(Actor actor, ReadService reads, SearchService search, HistoryService history)
{
    [McpServerTool(Name = "subtopic_read", ReadOnly = true)]
    [Description("Até 20 memórias do subtópico, com as ligações. Use next_cursor para continuar.")]
    public Task<SubtopicPage> Subtopic(long subtopic_id, long? cursor = null) =>
        reads.Subtopic(actor, subtopic_id, cursor);

    [McpServerTool(Name = "memory_read", ReadOnly = true)]
    [Description("A memória com partes, continuação e quem a agrega ou antecede. depth de 0 a 2.")]
    public Task<ReadResult> Read(long id, int depth = 1) => reads.Read(actor, id, depth);

    [McpServerTool(Name = "memory_search", ReadOnly = true)]
    [Description("Busca por relevância. Tente sinônimos antes de concluir que não existe. limit até 20.")]
    public Task<SearchResult> Search(string query, long? workspace_id = null, int limit = 10) =>
        search.Search(actor, query, workspace_id, limit);

    [McpServerTool(Name = "memory_history", ReadOnly = true)]
    [Description("Versões e eventos de uma memória.")]
    public Task<History> History(long id) => history.Of(actor, id);
}
