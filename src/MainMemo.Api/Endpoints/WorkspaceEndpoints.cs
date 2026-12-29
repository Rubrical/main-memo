using MainMemo.Core.Data;
using MainMemo.Core.Knowledge;

namespace MainMemo.Api.Endpoints;

public static class WorkspaceEndpoints
{
    public static void MapWorkspaceEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/me", async (HttpContext context, WorkspaceAccess access) =>
        {
            var workspaces = await access.ListWorkspaces(context.Actor());
            var personal = workspaces.First(workspace => workspace.Kind == WorkspaceKind.Personal);

            return new { personalWorkspaceId = personal.Id, workspaces };
        });

        api.MapGet("/workspaces/{id:long}/index", (long id, HttpContext context, IndexService index) =>
            index.Build(context.Actor(), id));

        api.MapGet("/workspaces/{id:long}/search", (long id, string q, HttpContext context, SearchService search) =>
            search.Search(context.Actor(), q, id, SearchService.MaxResults));
    }
}
