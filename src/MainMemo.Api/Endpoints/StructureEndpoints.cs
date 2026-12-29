using MainMemo.Core.Data;
using MainMemo.Core.Knowledge;

namespace MainMemo.Api.Endpoints;

public static class StructureEndpoints
{
    public static void MapStructureEndpoints(this RouteGroupBuilder api)
    {
        api.MapPost("/areas", (NodeRequest body, HttpContext context, StructureService structure) =>
            structure.CreateArea(context.Actor(), body.WorkspaceId ?? 0, body.Name!, body.Description));

        api.MapPost("/topics", (NodeRequest body, HttpContext context, StructureService structure) =>
            structure.CreateTopic(context.Actor(), body.AreaId ?? 0, body.Name!, body.Description));

        api.MapPost("/subtopics", (NodeRequest body, HttpContext context, StructureService structure) =>
            structure.CreateSubtopic(context.Actor(), body.TopicId ?? 0, body.Name!, body.Description));

        api.MapNodeChanges<Area>("areas", parentOf: _ => null);
        api.MapNodeChanges<Topic>("topics", parentOf: body => body.AreaId);
        api.MapNodeChanges<Subtopic>("subtopics", parentOf: body => body.TopicId);
    }

    private static void MapNodeChanges<TNode>(
        this RouteGroupBuilder api,
        string path,
        Func<NodeRequest, long?> parentOf) where TNode : Node
    {
        api.MapPatch($"/{path}/{{id:long}}", (long id, NodeRequest body, HttpContext context, StructureService structure) =>
            structure.Update<TNode>(context.Actor(), id, body.Name, body.Description, parentOf(body)));

        api.MapDelete($"/{path}/{{id:long}}", async (long id, HttpContext context, StructureService structure) =>
        {
            await structure.Delete<TNode>(context.Actor(), id);
            return Results.NoContent();
        });
    }
}
