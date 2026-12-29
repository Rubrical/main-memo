using MainMemo.Core.Knowledge;

namespace MainMemo.Api.Endpoints;

public static class TrashEndpoints
{
    public static void MapTrashEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/workspaces/{id:long}/trash", (long id, HttpContext context, TrashService trash) =>
            trash.List(context.Actor(), id));

        api.MapPost("/trash/{id:long}/restore", (long id, HttpContext context, TrashService trash) =>
            trash.Restore(context.Actor(), id));

        api.MapDelete("/trash/{id:long}", async (long id, HttpContext context, TrashService trash) =>
        {
            await trash.Purge(context.Actor(), id);
            return Results.NoContent();
        });
    }
}
