using System.Globalization;
using MainMemo.Core.Data;
using MainMemo.Core.Knowledge;
using Microsoft.EntityFrameworkCore;

namespace MainMemo.Core.Jobs;

public record JobInfo(long Id, string Kind, string Title, string? Body, string Status, DateTimeOffset? DueAt, string? DueText, string? TimeZone, string Recurrence, int Version, string? Result, string? LastError, DateTimeOffset CreatedAt);

/// <summary>Lembretes e pendências, sempre pessoais (RN-37).</summary>
public class JobService(MemoDb db, ReminderQueue queue, TimeProvider time)
{
    private static readonly CultureInfo Portuguese = CultureInfo.GetCultureInfo("pt-BR");

    public async Task<JobInfo> CreateReminder(Actor actor, string title, string? body, string localDateTime, string? timeZone = null, string? recurrence = null)
    {
        actor.Require(Actor.Jobs);
        var repeat = recurrence ?? "none";
        if (!Jobs.Recurrence.All.Contains(repeat)) throw DomainException.Validation($"recurrence é um de: {string.Join(", ", Jobs.Recurrence.All)}.");
        if (!DateTime.TryParseExact(localDateTime, ["yyyy-MM-ddTHH:mm", "yyyy-MM-ddTHH:mm:ss", "yyyy-MM-dd HH:mm"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var local))
            throw DomainException.Validation("local_datetime precisa ser como 2027-01-10T08:00, sem fuso.");
        var zoneId = string.IsNullOrWhiteSpace(timeZone) ? await db.Users.Where(u => u.Id == actor.UserId).Select(u => u.TimeZone).FirstAsync() : timeZone;
        var due = Jobs.Recurrence.ToUtc(local, Jobs.Recurrence.Zone(zoneId));
        if (due <= time.GetUtcNow()) throw DomainException.Validation($"A data já passou: {Describe(due, zoneId)}."); // JB-08
        var job = New(actor, "reminder", title, body, "scheduled");
        (job.DueAt, job.TimeZone, job.Recurrence, job.AnchorLocal) = (due, zoneId, repeat, local);
        await Add(job);
        queue.Offer(job); // JB-02
        return Info(job);
    }

    public async Task<JobInfo> CreateTask(Actor actor, string title, string? body)
    {
        actor.Require(Actor.Jobs);
        var job = New(actor, "task", title, body, "open");
        await Add(job);
        return Info(job);
    }

    public async Task<List<JobInfo>> List(Actor actor, string? kind = null, string? status = null)
    {
        actor.Require(Actor.Jobs);
        var jobs = await db.Jobs.AsNoTracking()
            .Where(j => j.UserId == actor.UserId && (kind == null || j.Kind == kind) && (status == null || j.Status == status))
            .OrderByDescending(j => j.Id).Take(200).ToListAsync();
        return jobs.Select(Info).ToList();
    }

    public Task<JobInfo> Complete(Actor actor, long id, int expectedVersion, string? result = null)
    {
        var text = TextRules.Optional(result, 2000, "resultado");
        return Change(actor, id, expectedVersion, job =>
        {
            if (job.Kind != "task" || job.Status != "open") throw DomainException.Validation("Só uma pendência aberta pode ser concluída.");
            (job.Status, job.Result, job.CompletedAt) = ("done", text, time.GetUtcNow());
        });
    }

    public Task<JobInfo> Cancel(Actor actor, long id, int expectedVersion) => Change(actor, id, expectedVersion, job =>
    {
        if (job.Status is not ("open" or "scheduled" or "sending" or "failed")) throw DomainException.Validation($"Não dá para cancelar um job '{job.Status}'.");
        job.Status = "cancelled";
    });

    private async Task<JobInfo> Change(Actor actor, long id, int expectedVersion, Action<Job> change)
    {
        actor.Require(Actor.Jobs);
        var info = await db.InTransaction(async () =>
        {
            var job = (await db.Jobs.FromSql($"select * from job where id = {id} for update").ToListAsync()).FirstOrDefault(j => j.UserId == actor.UserId)
                ?? throw DomainException.NotFound();
            if (job.Version != expectedVersion) throw DomainException.Conflict(Info(job));
            change(job);
            job.Version++;
            return Info(job);
        });
        queue.Remove(id);
        return info;
    }

    private Job New(Actor actor, string kind, string title, string? body, string status) => new()
    {
        UserId = actor.UserId, Kind = kind, Status = status, Title = TextRules.Content(title, 200, "título"),
        Body = TextRules.Optional(body, 2000, "texto"), CreatedVia = actor.ClientId, CreatedAt = time.GetUtcNow(),
    };

    private async Task Add(Job job)
    {
        db.Jobs.Add(job);
        await db.SaveChangesAsync();
    }

    /// <summary>Data por extenso, para eu perceber se o agente entendeu errado (JB-08).</summary>
    public static string Describe(DateTimeOffset due, string zoneId) =>
        TimeZoneInfo.ConvertTime(due, Jobs.Recurrence.Zone(zoneId)).ToString("dddd, d 'de' MMMM 'de' yyyy 'às' HH:mm", Portuguese) + $" ({zoneId})";

    private static JobInfo Info(Job j) => new(j.Id, j.Kind, j.Title, j.Body, j.Status, j.DueAt, j.DueAt is { } due ? Describe(due, j.TimeZone!) : null,
        j.TimeZone, j.Recurrence, j.Version, j.Result, j.LastError, j.CreatedAt);
}
