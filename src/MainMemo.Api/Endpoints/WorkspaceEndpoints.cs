using MainMemo.Core.Data;
using MainMemo.Core.Knowledge;
using MainMemo.Core.Users;

namespace MainMemo.Api.Endpoints;

public static class WorkspaceEndpoints
{
    public static void MapWorkspaceEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/me", async (HttpContext context, WorkspaceAccess access, UserDirectory users) =>
        {
            var actor = context.Actor();
            var user = await users.Get(actor.UserId);
            var workspaces = await access.ListWorkspaces(actor);
            var personal = workspaces.First(workspace => workspace.Kind == WorkspaceKind.Personal);

            return new
            {
                user.Id,
                user.Email,
                user.DisplayName,
                user.TimeZone,
                user.IsAdmin,
                personalWorkspaceId = personal.Id,
                workspaces,
            };
        });

        api.MapGet("/workspaces/{id:long}/index", (long id, HttpContext context, IndexService index) =>
            index.Build(context.Actor(), id));

        api.MapGet("/workspaces/{id:long}/search", (long id, string q, HttpContext context, SearchService search) =>
            search.Search(context.Actor(), q, id, SearchService.MaxResults));
    }
}
