using System.ComponentModel;
using MainMemo.Core;
using MainMemo.Core.Knowledge;
using ModelContextProtocol.Server;

namespace MainMemo.Api.Mcp;

[McpServerToolType]
public class StructureTools(Actor actor, WorkspaceAccess access, IndexService index, StructureService structure)
{
    [McpServerTool(Name = "workspace_list", ReadOnly = true)]
    [Description("Lista os workspaces do usuário.")]
    public Task<List<WorkspaceInfo>> ListWorkspaces()
    {
        actor.Require(Permissions.Read);
        return access.ListWorkspaces(actor);
    }

    [McpServerTool(Name = "memory_index", ReadOnly = true)]
    [Description("Árvore de áreas, tópicos e subtópicos com ids e contagens, sem conteúdo. Sem workspace_id usa o pessoal.")]
    public Task<WorkspaceIndex> Index(long? workspace_id = null, long? area_id = null, long? topic_id = null) =>
        index.Build(actor, workspace_id, area_id, topic_id);

    [McpServerTool(Name = "subtopic_ensure")]
    [Description("Devolve os ids de área, tópico e subtópico pelos nomes, criando só o que faltar.")]
    public Task<EnsureResult> Ensure(string area, string topic, string subtopic, long? workspace_id = null) =>
        structure.Ensure(actor, area, topic, subtopic, workspace_id);
}
