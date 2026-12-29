using MainMemo.Core.Data;

namespace MainMemo.Core.Knowledge;

public class SearchService(MemoDb db, WorkspaceAccess access)
{
    public const int MaxResults = 20;

    /// <summary>Sem workspace, procura em todos os do usuário.</summary>
    public async Task<SearchResult> Search(Actor actor, string query, long? workspaceId = null, int limit = 10)
    {
        actor.Require(Permissions.Read);
        if (string.IsNullOrWhiteSpace(query)) throw DomainException.Validation("Informe o que buscar.");

        var workspaces = await Scope(actor, workspaceId);
        var hits = await db.SearchMemories(workspaces, query, Math.Clamp(limit, 1, MaxResults));

        return new SearchResult(Notice.Data, hits);
    }

    private async Task<long[]> Scope(Actor actor, long? workspaceId)
    {
        if (workspaceId is not { } workspace) return await access.WorkspaceIds(actor);

        await access.RoleIn(actor, workspace);
        return [workspace];
    }
}
