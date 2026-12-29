using MainMemo.Core.Data;
using MainMemo.Core.Jobs;

namespace MainMemo.Api.Endpoints;

public static class JobEndpoints
{
    public static void MapJobEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/jobs", (string? kind, string? status, HttpContext context, JobService jobs) =>
            jobs.List(context.Actor(), kind, status));

        api.MapPost("/jobs", (CreateJobRequest body, HttpContext context, JobService jobs) =>
            body.Kind == JobKind.Reminder
                ? jobs.CreateReminder(context.Actor(), new ReminderRequest(
                    body.Title, body.Body, body.LocalDatetime ?? "", body.TimeZone, body.Recurrence))
                : jobs.CreateTask(context.Actor(), body.Title, body.Body));

        api.MapPost("/jobs/{id:long}/cancel", (long id, ChangeJobRequest body, HttpContext context, JobService jobs) =>
            jobs.Cancel(context.Actor(), id, body.ExpectedVersion));

        api.MapPost("/jobs/{id:long}/complete", (long id, ChangeJobRequest body, HttpContext context, JobService jobs) =>
            jobs.Complete(context.Actor(), id, body.ExpectedVersion, body.Result));
    }
}
