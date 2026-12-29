using System.Globalization;
using MainMemo.Core.Data;
using MainMemo.Core.Knowledge;
using Microsoft.EntityFrameworkCore;

namespace MainMemo.Core.Jobs;

/// <summary>Lembretes e pendências, sempre pessoais (RN-37).</summary>
public class JobService(MemoDb db, ReminderQueue queue, TimeProvider time)
{
    private const int MaxTitle = 200;
    private const int MaxListed = 200;

    private static readonly string[] DateFormats = ["yyyy-MM-ddTHH:mm", "yyyy-MM-ddTHH:mm:ss", "yyyy-MM-dd HH:mm"];

    public async Task<JobSummary> CreateReminder(Actor actor, ReminderRequest request)
    {
        actor.Require(Permissions.Jobs);

        var recurrence = ParseRecurrence(request.Recurrence);
        var local = ParseLocalDateTime(request.LocalDateTime);
        var zoneId = await ResolveZone(actor, request.TimeZone);
        var due = Jobs.Recurrence.ToUtc(local, Jobs.Recurrence.Zone(zoneId));

        if (due <= time.GetUtcNow()) // JB-08
        {
            throw DomainException.Validation($"A data já passou: {DateDescriber.Describe(due, zoneId)}.");
        }

        var job = NewJob(actor, JobKind.Reminder, JobStatus.Scheduled, request.Title, request.Body);
        job.DueAt = due;
        job.TimeZone = zoneId;
        job.Recurrence = recurrence;
        job.AnchorLocal = local;

        await Add(job);
        queue.Offer(job); // JB-02

        return JobSummary.From(job);
    }

    public async Task<JobSummary> CreateTask(Actor actor, string title, string? body)
    {
        actor.Require(Permissions.Jobs);

        var job = NewJob(actor, JobKind.Task, JobStatus.Open, title, body);
        await Add(job);

        return JobSummary.From(job);
    }

    public async Task<List<JobSummary>> List(Actor actor, string? kind = null, string? status = null)
    {
        actor.Require(Permissions.Jobs);

        var jobs = await db.Jobs
            .AsNoTracking()
            .Where(job => job.UserId == actor.UserId)
            .Where(job => kind == null || job.Kind == kind)
            .Where(job => status == null || job.Status == status)
            .OrderByDescending(job => job.Id)
            .Take(MaxListed)
            .ToListAsync();

        return jobs.Select(JobSummary.From).ToList();
    }

    public Task<JobSummary> Complete(Actor actor, long id, int expectedVersion, string? result = null)
    {
        var text = TextRules.Optional(result, TextRules.MaxContent, "resultado");

        return Change(actor, id, expectedVersion, job =>
        {
            if (job.Kind != JobKind.Task || job.Status != JobStatus.Open)
            {
                throw DomainException.Validation("Só uma pendência aberta pode ser concluída.");
            }

            job.Status = JobStatus.Done;
            job.Result = text;
            job.CompletedAt = time.GetUtcNow();
        });
    }

    public Task<JobSummary> Cancel(Actor actor, long id, int expectedVersion) =>
        Change(actor, id, expectedVersion, job =>
        {
            var cancellable = job.Status
                is JobStatus.Open or JobStatus.Scheduled or JobStatus.Sending or JobStatus.Failed;

            if (!cancellable) throw DomainException.Validation($"Não dá para cancelar um job '{job.Status}'.");

            job.Status = JobStatus.Cancelled;
        });

    private async Task<JobSummary> Change(Actor actor, long id, int expectedVersion, Action<Job> change)
    {
        actor.Require(Permissions.Jobs);

        var summary = await db.InTransaction(async () =>
        {
            var job = await LockOwn(actor, id);
            if (job.Version != expectedVersion) throw DomainException.VersionConflict(JobSummary.From(job));

            change(job);
            job.Version++;
            return JobSummary.From(job);
        });

        queue.Remove(id);
        return summary;
    }

    private async Task<Job> LockOwn(Actor actor, long id)
    {
        var rows = await db.Jobs.FromSql($"select * from job where id = {id} for update").ToListAsync();

        return rows.FirstOrDefault(job => job.UserId == actor.UserId) ?? throw DomainException.NotFound();
    }

    private static string ParseRecurrence(string? value)
    {
        var recurrence = value ?? Jobs.Recurrence.None;
        if (Jobs.Recurrence.All.Contains(recurrence)) return recurrence;

        throw DomainException.Validation($"recurrence é um de: {string.Join(", ", Jobs.Recurrence.All)}.");
    }

    private static DateTime ParseLocalDateTime(string value)
    {
        var parsed = DateTime.TryParseExact(
            value, DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var local);

        if (parsed) return local;

        throw DomainException.Validation("local_datetime precisa ser como 2027-01-10T08:00, sem fuso.");
    }

    private async Task<string> ResolveZone(Actor actor, string? requested)
    {
        if (!string.IsNullOrWhiteSpace(requested)) return requested;

        return await db.Users.Where(user => user.Id == actor.UserId).Select(user => user.TimeZone).FirstAsync();
    }

    private Job NewJob(Actor actor, string kind, string status, string title, string? body) => new()
    {
        UserId = actor.UserId,
        Kind = kind,
        Status = status,
        Title = TextRules.Content(title, MaxTitle, "título"),
        Body = TextRules.Optional(body, TextRules.MaxContent, "texto"),
        CreatedVia = actor.ClientId,
        CreatedAt = time.GetUtcNow(),
    };

    private async Task Add(Job job)
    {
        db.Jobs.Add(job);
        await db.SaveChangesAsync();
    }
}
