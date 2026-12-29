using MainMemo.Core.Knowledge;

namespace MainMemo.Api.Endpoints;

public static class MemoryEndpoints
{
    public static void MapMemoryEndpoints(this RouteGroupBuilder api)
    {
        api.MapReadingEndpoints();
        api.MapWritingEndpoints();
        api.MapLinkEndpoints();
    }

    private static void MapReadingEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/subtopics/{id:long}/memories", (long id, long? cursor, HttpContext context, ReadService reads) =>
            reads.Subtopic(context.Actor(), id, cursor));

        api.MapGet("/memories/{id:long}", (long id, int? depth, HttpContext context, ReadService reads) =>
            reads.Read(context.Actor(), id, depth ?? 1));

        api.MapGet("/memories/{id:long}/history", (long id, HttpContext context, HistoryService history) =>
            history.Of(context.Actor(), id));
    }

    private static void MapWritingEndpoints(this RouteGroupBuilder api)
    {
        api.MapPost("/memories", (WriteRequest body, HttpContext context, MemoryService memories) =>
            memories.Write(context.Actor(), body));

        api.MapPut("/memories/{id:long}", (long id, UpdateMemoryRequest body, HttpContext context, MemoryService memories) =>
            memories.Update(context.Actor(), id, body.ExpectedVersion, body.Content, body.External));

        api.MapDelete("/memories/{id:long}", (long id, int expectedVersion, HttpContext context, MemoryService memories) =>
            memories.Delete(context.Actor(), id, expectedVersion));

        api.MapPost("/memories/{id:long}/move", (long id, MoveRequest body, HttpContext context, MemoryService memories) =>
            memories.Move(context.Actor(), id, body.SubtopicId));

        api.MapPost("/memories/{id:long}/revert", (long id, RevertRequest body, HttpContext context, MemoryService memories) =>
            memories.Revert(context.Actor(), id, body.ExpectedVersion, body.ToVersion));
    }

    private static void MapLinkEndpoints(this RouteGroupBuilder api)
    {
        const string path = "/memories/{id:long}/links/{targetId:long}";

        api.MapPut(path, (long id, long targetId, LinkRequest body, HttpContext context, LinkService links) =>
            links.Link(context.Actor(), id, targetId, body.Kind, body.Position));

        api.MapDelete(path, async (long id, long targetId, HttpContext context, LinkService links) =>
        {
            await links.Unlink(context.Actor(), id, targetId);
            return Results.NoContent();
        });
    }
}
