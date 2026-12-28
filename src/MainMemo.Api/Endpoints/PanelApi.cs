using MainMemo.Core;
using MainMemo.Core.Auth;
using MainMemo.Core.Data;
using MainMemo.Core.Jobs;
using MainMemo.Core.Knowledge;

namespace MainMemo.Api.Endpoints;

/// <summary>API do painel (seção 9): camada fina sobre os mesmos serviços do MCP.</summary>
public static class PanelApi
{
    public record NodeBody(long? WorkspaceId, long? AreaId, long? TopicId, string? Name, string? Description);
    public record UpdateBody(int ExpectedVersion, string Content, bool? External);
    public record RevertBody(int ExpectedVersion, int ToVersion);
    public record MoveBody(long SubtopicId);
    public record LinkBody(string Kind, int? Position);
    public record ClientBody(string Name, string Transport, string[]? Permissions);
    public record JobBody(string Kind, string Title, string? Body, string? LocalDatetime, string? TimeZone, string? Recurrence);
    public record VersionBody(int ExpectedVersion, string? Result);

    private static Actor Actor(this HttpContext context) => (Actor)context.Items[typeof(Actor)]!;

    public static void MapPanelApi(this WebApplication app)
    {
        var api = app.MapGroup("/api");
        api.MapGet("/me", async (HttpContext c, Access access) =>
        {
            var workspaces = await access.Workspaces(c.Actor());
            return new { personalWorkspaceId = workspaces.First(w => w.Kind == "personal").Id, workspaces };
        });
        api.MapGet("/workspaces/{id:long}/index", (long id, HttpContext c, StructureService s) => s.Index(c.Actor(), id));
        api.MapGet("/workspaces/{id:long}/search", (long id, string q, HttpContext c, ReadService r) => r.Search(c.Actor(), q, id, 20));
        api.MapGet("/workspaces/{id:long}/trash", (long id, HttpContext c, MemoryService m) => m.Trash(c.Actor(), id));

        api.MapPost("/areas", (NodeBody b, HttpContext c, StructureService s) => s.CreateArea(c.Actor(), b.WorkspaceId ?? 0, b.Name!, b.Description));
        api.MapPost("/topics", (NodeBody b, HttpContext c, StructureService s) => s.CreateTopic(c.Actor(), b.AreaId ?? 0, b.Name!, b.Description));
        api.MapPost("/subtopics", (NodeBody b, HttpContext c, StructureService s) => s.CreateSubtopic(c.Actor(), b.TopicId ?? 0, b.Name!, b.Description));
        api.MapNode<Area>("areas", _ => null);
        api.MapNode<Topic>("topics", b => b.AreaId);
        api.MapNode<Subtopic>("subtopics", b => b.TopicId);

        api.MapGet("/subtopics/{id:long}/memories", (long id, long? cursor, HttpContext c, ReadService r) => r.Subtopic(c.Actor(), id, cursor));
        api.MapPost("/memories", (WriteRequest b, HttpContext c, MemoryService m) => m.Write(c.Actor(), b));
        api.MapGet("/memories/{id:long}", (long id, int? depth, HttpContext c, ReadService r) => r.Read(c.Actor(), id, depth ?? 1));
        api.MapPut("/memories/{id:long}", (long id, UpdateBody b, HttpContext c, MemoryService m) => m.Update(c.Actor(), id, b.ExpectedVersion, b.Content, b.External));
        api.MapDelete("/memories/{id:long}", (long id, int expectedVersion, HttpContext c, MemoryService m) => m.Delete(c.Actor(), id, expectedVersion));
        api.MapPost("/memories/{id:long}/move", (long id, MoveBody b, HttpContext c, MemoryService m) => m.Move(c.Actor(), id, b.SubtopicId));
        api.MapGet("/memories/{id:long}/history", (long id, HttpContext c, ReadService r) => r.History(c.Actor(), id));
        api.MapPost("/memories/{id:long}/revert", (long id, RevertBody b, HttpContext c, MemoryService m) => m.Revert(c.Actor(), id, b.ExpectedVersion, b.ToVersion));
        api.MapPut("/memories/{id:long}/links/{targetId:long}", (long id, long targetId, LinkBody b, HttpContext c, LinkService l) => l.Link(c.Actor(), id, targetId, b.Kind, b.Position));
        api.MapDelete("/memories/{id:long}/links/{targetId:long}", async (long id, long targetId, HttpContext c, LinkService l) =>
        {
            await l.Unlink(c.Actor(), id, targetId);
            return Results.NoContent();
        });
        api.MapPost("/trash/{id:long}/restore", (long id, HttpContext c, MemoryService m) => m.Restore(c.Actor(), id));
        api.MapDelete("/trash/{id:long}", async (long id, HttpContext c, MemoryService m) =>
        {
            await m.Purge(c.Actor(), id);
            return Results.NoContent();
        });

        api.MapGet("/clients", (HttpContext c, ClientService s) => s.List(c.Actor()));
        api.MapPost("/clients", (ClientBody b, HttpContext c, ClientService s) => s.Create(c.Actor().UserId, b.Name, b.Transport, b.Permissions));
        api.MapPost("/clients/{id:long}/rotate", (long id, HttpContext c, ClientService s) => s.Rotate(c.Actor(), id));
        api.MapPost("/clients/{id:long}/revoke", (long id, HttpContext c, ClientService s) => s.Revoke(c.Actor(), id));
        api.MapPost("/clients/{id:long}/unblock", (long id, HttpContext c, ClientService s) => s.Unblock(c.Actor(), id));

        api.MapGet("/jobs", (string? kind, string? status, HttpContext c, JobService s) => s.List(c.Actor(), kind, status));
        api.MapPost("/jobs", (JobBody b, HttpContext c, JobService s) => b.Kind == "reminder"
            ? s.CreateReminder(c.Actor(), b.Title, b.Body, b.LocalDatetime ?? "", b.TimeZone, b.Recurrence)
            : s.CreateTask(c.Actor(), b.Title, b.Body));
        api.MapPost("/jobs/{id:long}/cancel", (long id, VersionBody b, HttpContext c, JobService s) => s.Cancel(c.Actor(), id, b.ExpectedVersion));
        api.MapPost("/jobs/{id:long}/complete", (long id, VersionBody b, HttpContext c, JobService s) => s.Complete(c.Actor(), id, b.ExpectedVersion, b.Result));
    }

    private static void MapNode<T>(this RouteGroupBuilder api, string path, Func<NodeBody, long?> parent) where T : Node
    {
        api.MapPatch($"/{path}/{{id:long}}", (long id, NodeBody b, HttpContext c, StructureService s) => s.Update<T>(c.Actor(), id, b.Name, b.Description, parent(b)));
        api.MapDelete($"/{path}/{{id:long}}", async (long id, HttpContext c, StructureService s) =>
        {
            await s.Delete<T>(c.Actor(), id);
            return Results.NoContent();
        });
    }
}
