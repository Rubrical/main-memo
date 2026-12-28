using System.ComponentModel;
using MainMemo.Core;
using MainMemo.Core.Knowledge;
using ModelContextProtocol.Server;

namespace MainMemo.Api.Mcp;

[McpServerToolType]
public class MemoryTools(Actor actor, Access access, StructureService structure, MemoryService memories, ReadService reads, LinkService links)
{
    [McpServerTool(Name = "workspace_list", ReadOnly = true), Description("Lista os workspaces do usuário.")]
    public Task<List<WorkspaceInfo>> Workspaces()
    {
        actor.Require(Actor.Read);
        return access.Workspaces(actor);
    }

    [McpServerTool(Name = "memory_index", ReadOnly = true), Description("Árvore de áreas, tópicos e subtópicos com ids e contagens, sem conteúdo. Sem workspace_id usa o pessoal.")]
    public Task<WorkspaceIndex> Index(long? workspace_id = null, long? area_id = null, long? topic_id = null) => structure.Index(actor, workspace_id, area_id, topic_id);

    [McpServerTool(Name = "subtopic_read", ReadOnly = true), Description("Até 20 memórias do subtópico, com as ligações. Use next_cursor para continuar.")]
    public Task<SubtopicPage> Subtopic(long subtopic_id, long? cursor = null) => reads.Subtopic(actor, subtopic_id, cursor);

    [McpServerTool(Name = "memory_read", ReadOnly = true), Description("A memória com partes, continuação e quem a agrega ou antecede. depth de 0 a 2.")]
    public Task<ReadResult> Read(long id, int depth = 1) => reads.Read(actor, id, depth);

    [McpServerTool(Name = "memory_search", ReadOnly = true), Description("Busca por relevância. Tente sinônimos antes de concluir que não existe. limit até 20.")]
    public Task<SearchResult> Search(string query, long? workspace_id = null, int limit = 10) => reads.Search(actor, query, workspace_id, limit);

    [McpServerTool(Name = "memory_history", ReadOnly = true), Description("Versões e eventos de uma memória.")]
    public Task<History> History(long id) => reads.History(actor, id);

    [McpServerTool(Name = "subtopic_ensure"), Description("Devolve os ids de área, tópico e subtópico pelos nomes, criando só o que faltar.")]
    public Task<EnsureResult> Ensure(string area, string topic, string subtopic, long? workspace_id = null) => structure.Ensure(actor, area, topic, subtopic, workspace_id);

    [McpServerTool(Name = "memory_write"), Description("Grava uma memória (até 2.000 caracteres, uma ideia). parts: até 20 textos, cria descrição e partes de uma vez. part_of_id anexa como parte; continues_id como continuação. external=true se veio de página, e-mail ou documento. Nunca grave segredos.")]
    public Task<WriteResult> Write(long subtopic_id, string content, bool external = false, string[]? parts = null, long? part_of_id = null, long? continues_id = null) =>
        memories.Write(actor, new(subtopic_id, content, external, parts, part_of_id, continues_id));

    [McpServerTool(Name = "memory_update"), Description("Substitui o conteúdo. Exige a versão lida em expected_version.")]
    public Task<UpdateResult> Update(long id, int expected_version, string content, bool? external = null) => memories.Update(actor, id, expected_version, content, external);

    [McpServerTool(Name = "memory_link"), Description("Liga duas memórias. kind: 'part' (alvo é parte da origem) ou 'continuation' (alvo continua a origem).")]
    public Task<LinkInfo> Link(long source_id, long target_id, string kind, int? position = null) => links.Link(actor, source_id, target_id, kind, position);

    [McpServerTool(Name = "memory_unlink"), Description("Desfaz a ligação entre duas memórias.")]
    public async Task<object> Unlink(long source_id, long target_id)
    {
        await links.Unlink(actor, source_id, target_id);
        return new { unlinked = true };
    }

    [McpServerTool(Name = "memory_delete", Destructive = true), Description("Move para a lixeira (expurgo em 7 dias). Exige expected_version.")]
    public Task<DeleteResult> Delete(long id, int expected_version) => memories.Delete(actor, id, expected_version);
}
