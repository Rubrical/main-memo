using System.Collections.Concurrent;
using MainMemo.Core.Data;

namespace MainMemo.Core.Jobs;

/// <summary>Lista em memória dos lembretes próximos (JB-01). Acorda o agendador quando muda.</summary>
public class ReminderQueue(TimeProvider time)
{
    public static readonly TimeSpan Horizon = TimeSpan.FromMinutes(65);

    private readonly ConcurrentDictionary<long, PendingReminder> items = new();
    private TaskCompletionSource changed = NewSignal();

    public DateTimeOffset? NextDue => items.IsEmpty ? null : items.Values.Min(item => item.DueAt);

    /// <summary>Entra na lista se vence dentro da janela.</summary>
    public void Offer(Job job)
    {
        if (job.DueAt is not { } due || due > time.GetUtcNow() + Horizon) return;

        items[job.Id] = new(job.Id, due, job.Version);
        changed.TrySetResult();
    }

    public void Remove(long jobId) => items.TryRemove(jobId, out _);

    public List<PendingReminder> TakeDue()
    {
        var now = time.GetUtcNow();
        var due = items.Values.Where(item => item.DueAt <= now).OrderBy(item => item.DueAt).ToList();

        foreach (var item in due)
        {
            items.TryRemove(item.JobId, out _);
        }

        return due;
    }

    /// <summary>Completa na próxima inclusão.</summary>
    public Task WaitForChange()
    {
        if (changed.Task.IsCompleted) changed = NewSignal();

        return changed.Task;
    }

    private static TaskCompletionSource NewSignal() => new(TaskCreationOptions.RunContinuationsAsynchronously);
}
