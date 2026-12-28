using System.Collections.Concurrent;
using MainMemo.Core.Auth;
using MainMemo.Core.Data;
using MainMemo.Core.Email;
using MainMemo.Core.Knowledge;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace MainMemo.Core.Jobs;

public record Pending(long Id, DateTimeOffset DueAt, int Version);

/// <summary>Lista em memória dos lembretes próximos (JB-01). Acorda o agendador quando muda.</summary>
public class ReminderQueue(TimeProvider time)
{
    public static readonly TimeSpan Horizon = TimeSpan.FromMinutes(65);
    private readonly ConcurrentDictionary<long, Pending> items = new();
    private TaskCompletionSource changed = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public void Offer(Job job)
    {
        if (job.DueAt is not { } due || due > time.GetUtcNow() + Horizon) return;
        items[job.Id] = new(job.Id, due, job.Version);
        changed.TrySetResult();
    }

    public void Remove(long id) => items.TryRemove(id, out _);

    public List<Pending> TakeDue()
    {
        var now = time.GetUtcNow();
        var due = items.Values.Where(p => p.DueAt <= now).OrderBy(p => p.DueAt).ToList();
        foreach (var p in due) items.TryRemove(p.Id, out _);
        return due;
    }

    public DateTimeOffset? NextDue => items.IsEmpty ? null : items.Values.Min(p => p.DueAt);

    public Task Changed()
    {
        if (changed.Task.IsCompleted) changed = new(TaskCreationOptions.RunContinuationsAsynchronously);
        return changed.Task;
    }
}

/// <summary>Envia os lembretes vencidos (JB-03 a JB-06).</summary>
public class ReminderSender(MemoDb db, ReminderQueue queue, IEmailSender email, TimeProvider time, ILogger<ReminderSender> logger)
{
    private static readonly int[] RetryMinutes = [1, 5, 15];

    public async Task SendDue(CancellationToken cancellation = default)
    {
        foreach (var pending in queue.TakeDue()) await Send(pending, cancellation);
    }

    private async Task Send(Pending pending, CancellationToken cancellation)
    {
        var now = time.GetUtcNow();
        // JB-03: reserva antes de enviar; zero linhas = cancelado, alterado ou já enviado.
        var reserved = await db.Database.ExecuteSqlAsync($"""
            update job set status = 'sending', sending_since = {now}, attempts = attempts + 1
             where id = {pending.Id} and status = 'scheduled' and due_at = {pending.DueAt} and version = {pending.Version}
            """, cancellation);
        if (reserved == 0) return;
        db.ChangeTracker.Clear();
        var job = await db.Jobs.FirstAsync(j => j.Id == pending.Id, cancellation);
        var zone = Recurrence.Zone(job.TimeZone!);
        var occurrence = Recurrence.Latest(job.AnchorLocal!.Value, zone, job.Recurrence, now);
        var late = now - occurrence > TimeSpan.FromMinutes(2);
        try
        {
            var to = await db.Users.Where(u => u.Id == job.UserId).Select(u => u.Email).FirstAsync(cancellation);
            await email.Send(new(to, $"Lembrete{(late ? " (atrasado)" : "")}: {job.Title}",
                $"{job.Body ?? job.Title}\n\nMarcado para {JobService.Describe(occurrence, job.TimeZone!)}.",
                $"job-{job.Id}-{occurrence.ToUnixTimeSeconds()}@main-memo"), cancellation); // JB-05
            var next = Recurrence.Next(job.AnchorLocal.Value, zone, job.Recurrence, now);
            (job.Status, job.DueAt, job.LastSentAt, job.Attempts, job.LastError) = (next is null ? "sent" : "scheduled", next ?? job.DueAt, now, 0, null);
        }
        catch (Exception e)
        {
            logger.LogError(e, "Falha ao enviar o lembrete {Job}", job.Id);
            var retry = job.Attempts <= RetryMinutes.Length;
            (job.Status, job.LastError) = (retry ? "scheduled" : "failed", e.Message.Length > 500 ? e.Message[..500] : e.Message);
            if (retry) job.DueAt = now.AddMinutes(RetryMinutes[job.Attempts - 1]); // JB-04
        }
        job.SendingSince = null;
        try
        {
            await db.SaveChangesAsync(cancellation);
            if (job.Status == "scheduled") queue.Offer(job);
        }
        catch (DbUpdateConcurrencyException) { } // cancelado durante o envio: o cancelamento vale
    }
}

/// <summary>Rotina da partida e de cada hora cheia: o único despertar do banco (seção 8).</summary>
public class HourlyRoutine(MemoDb db, ReminderQueue queue, MemoryService memories, ClientRegistry registry, TimeProvider time)
{
    public async Task Run(CancellationToken cancellation = default)
    {
        var now = time.GetUtcNow();
        var stuck = now.AddMinutes(-10);
        await db.Jobs.Where(j => j.Status == "sending" && j.SendingSince < stuck)
            .ExecuteUpdateAsync(s => s.SetProperty(j => j.Status, "scheduled"), cancellation);
        var horizon = now + ReminderQueue.Horizon;
        foreach (var job in await db.Jobs.AsNoTracking().Where(j => j.Kind == "reminder" && j.Status == "scheduled" && j.DueAt <= horizon).ToListAsync(cancellation))
            queue.Offer(job);
        await memories.PurgeExpired();
        await registry.Flush(db);
        await registry.Load(db); // pega clientes criados pela CLI
    }
}

public class Scheduler(IServiceScopeFactory scopes, ReminderQueue queue, TimeProvider time, ILogger<Scheduler> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stopping)
    {
        var nextRoutine = time.GetUtcNow();
        while (!stopping.IsCancellationRequested)
        {
            try
            {
                var changed = queue.Changed();
                if (time.GetUtcNow() >= nextRoutine)
                {
                    await InScope<HourlyRoutine>(r => r.Run(stopping));
                    var now = time.GetUtcNow();
                    nextRoutine = now.AddTicks(TimeSpan.TicksPerHour - now.Ticks % TimeSpan.TicksPerHour);
                }
                if (queue.NextDue is { } due && due <= time.GetUtcNow()) await InScope<ReminderSender>(s => s.SendDue(stopping));
                var wake = queue.NextDue is { } next && next < nextRoutine ? next : nextRoutine;
                var wait = wake - time.GetUtcNow();
                if (wait > TimeSpan.Zero) await Task.WhenAny(changed, Task.Delay(wait, time, stopping));
            }
            catch (OperationCanceledException) when (stopping.IsCancellationRequested) { }
            catch (Exception e)
            {
                logger.LogError(e, "Falha no agendador; nova tentativa em 1 minuto");
                await Task.Delay(TimeSpan.FromMinutes(1), time, stopping);
            }
        }
    }

    private async Task InScope<T>(Func<T, Task> work) where T : notnull
    {
        await using var scope = scopes.CreateAsyncScope();
        await work(scope.ServiceProvider.GetRequiredService<T>());
    }
}
