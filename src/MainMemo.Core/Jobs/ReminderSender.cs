using MainMemo.Core.Data;
using MainMemo.Core.Email;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace MainMemo.Core.Jobs;

/// <summary>Envia os lembretes vencidos (JB-03 a JB-06).</summary>
public class ReminderSender(
    MemoDb db,
    ReminderQueue queue,
    IEmailSender email,
    TimeProvider time,
    ILogger<ReminderSender> logger)
{
    private const int MaxErrorLength = 500;
    private static readonly int[] RetryDelaysInMinutes = [1, 5, 15];
    private static readonly TimeSpan LateTolerance = TimeSpan.FromMinutes(2);

    public async Task SendDue(CancellationToken cancellation = default)
    {
        foreach (var pending in queue.TakeDue())
        {
            await Send(pending, cancellation);
        }
    }

    private async Task Send(PendingReminder pending, CancellationToken cancellation)
    {
        if (!await Reserve(pending, cancellation)) return;

        db.ChangeTracker.Clear();
        var job = await db.Jobs.FirstAsync(job => job.Id == pending.JobId, cancellation);

        try
        {
            await Deliver(job, cancellation);
            MarkDelivered(job);
        }
        catch (Exception error)
        {
            logger.LogError(error, "Falha ao enviar o lembrete {Job}", job.Id);
            MarkFailed(job, error);
        }

        await Save(job, cancellation);
    }

    /// <summary>JB-03: zero linhas afetadas significa cancelado, alterado ou já enviado.</summary>
    private async Task<bool> Reserve(PendingReminder pending, CancellationToken cancellation)
    {
        var now = time.GetUtcNow();

        var rows = await db.Database.ExecuteSqlAsync($"""
            update job set status = 'sending', sending_since = {now}, attempts = attempts + 1
             where id = {pending.JobId} and status = 'scheduled' and due_at = {pending.DueAt}
               and version = {pending.Version}
               and exists (select 1 from app_user u where u.id = job.user_id and u.disabled_at is null)
            """, cancellation);

        return rows > 0;
    }

    private async Task Deliver(Job job, CancellationToken cancellation)
    {
        var now = time.GetUtcNow();
        var zone = Recurrence.Zone(job.TimeZone!);
        var occurrence = Recurrence.Latest(job.AnchorLocal!.Value, zone, job.Recurrence, now);
        var lateMark = now - occurrence > LateTolerance ? " (atrasado)" : "";

        var address = await db.Users
            .Where(user => user.Id == job.UserId)
            .Select(user => user.Email)
            .FirstAsync(cancellation);

        var message = new EmailMessage(
            address!,
            $"Lembrete{lateMark}: {job.Title}",
            $"{job.Body ?? job.Title}\n\nMarcado para {DateDescriber.Describe(occurrence, job.TimeZone!)}.",
            MessageId: $"job-{job.Id}-{occurrence.ToUnixTimeSeconds()}@main-memo"); // JB-05

        await email.Send(message, cancellation);
    }

    private void MarkDelivered(Job job)
    {
        var now = time.GetUtcNow();
        var zone = Recurrence.Zone(job.TimeZone!);
        var next = Recurrence.Next(job.AnchorLocal!.Value, zone, job.Recurrence, now);

        job.Status = next is null ? JobStatus.Sent : JobStatus.Scheduled;
        job.DueAt = next ?? job.DueAt;
        job.LastSentAt = now;
        job.Attempts = 0;
        job.LastError = null;
    }

    /// <summary>JB-04: tenta de novo em 1, 5 e 15 minutos; depois desiste.</summary>
    private void MarkFailed(Job job, Exception error)
    {
        var canRetry = job.Attempts <= RetryDelaysInMinutes.Length;

        job.Status = canRetry ? JobStatus.Scheduled : JobStatus.Failed;
        job.LastError = error.Message.Length > MaxErrorLength ? error.Message[..MaxErrorLength] : error.Message;

        if (canRetry)
        {
            job.DueAt = time.GetUtcNow().AddMinutes(RetryDelaysInMinutes[job.Attempts - 1]);
        }
    }

    private async Task Save(Job job, CancellationToken cancellation)
    {
        job.SendingSince = null;

        try
        {
            await db.SaveChangesAsync(cancellation);
        }
        catch (DbUpdateConcurrencyException)
        {
            return; // cancelado durante o envio: o cancelamento vale
        }

        if (job.Status == JobStatus.Scheduled) queue.Offer(job);
    }
}
