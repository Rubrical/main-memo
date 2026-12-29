using MainMemo.Core.Clients;
using MainMemo.Core.Data;
using MainMemo.Core.Knowledge;
using Microsoft.EntityFrameworkCore;

namespace MainMemo.Core.Jobs;

/// <summary>Roda na partida e a cada hora cheia: o único momento em que o servidor acorda o banco sozinho.</summary>
public class HourlyRoutine(
    MemoDb db,
    ReminderQueue queue,
    TrashService trash,
    ClientRegistry registry,
    TimeProvider time)
{
    private static readonly TimeSpan StuckAfter = TimeSpan.FromMinutes(10);

    public async Task Run(CancellationToken cancellation = default)
    {
        await ReleaseStuckReminders(cancellation);
        await LoadUpcomingReminders(cancellation);
        await trash.PurgeExpired();
        await registry.FlushLastUse(db);
        await registry.Load(db); // pega clientes criados pela linha de comando
    }

    private Task ReleaseStuckReminders(CancellationToken cancellation)
    {
        var limit = time.GetUtcNow() - StuckAfter;

        return db.Jobs
            .Where(job => job.Status == JobStatus.Sending && job.SendingSince < limit)
            .ExecuteUpdateAsync(update => update.SetProperty(job => job.Status, JobStatus.Scheduled), cancellation);
    }

    private async Task LoadUpcomingReminders(CancellationToken cancellation)
    {
        var horizon = time.GetUtcNow() + ReminderQueue.Horizon;

        var upcoming = await db.Jobs
            .AsNoTracking()
            .Where(job => job.Kind == JobKind.Reminder && job.Status == JobStatus.Scheduled && job.DueAt <= horizon)
            .Where(job => db.Users.Any(user => user.Id == job.UserId && user.DisabledAt == null))
            .ToListAsync(cancellation);

        foreach (var job in upcoming)
        {
            queue.Offer(job);
        }
    }
}
