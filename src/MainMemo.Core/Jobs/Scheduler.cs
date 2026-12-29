using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace MainMemo.Core.Jobs;

/// <summary>Dorme até o próximo lembrete ou a próxima hora cheia.</summary>
public class Scheduler(
    IServiceScopeFactory scopes,
    ReminderQueue queue,
    TimeProvider time,
    ILogger<Scheduler> logger) : BackgroundService
{
    private static readonly TimeSpan PauseAfterError = TimeSpan.FromMinutes(1);

    private DateTimeOffset nextRoutine;

    protected override async Task ExecuteAsync(CancellationToken stopping)
    {
        nextRoutine = time.GetUtcNow();

        while (!stopping.IsCancellationRequested)
        {
            try
            {
                await Tick(stopping);
            }
            catch (OperationCanceledException) when (stopping.IsCancellationRequested)
            {
                return;
            }
            catch (Exception error)
            {
                logger.LogError(error, "Falha no agendador; nova tentativa em 1 minuto");
                await Task.Delay(PauseAfterError, time, stopping);
            }
        }
    }

    private async Task Tick(CancellationToken stopping)
    {
        var queueChanged = queue.WaitForChange();

        if (time.GetUtcNow() >= nextRoutine)
        {
            await InScope<HourlyRoutine>(routine => routine.Run(stopping));
            nextRoutine = NextFullHour(time.GetUtcNow());
        }

        if (queue.NextDue <= time.GetUtcNow())
        {
            await InScope<ReminderSender>(sender => sender.SendDue(stopping));
        }

        await SleepUntilNextEvent(queueChanged, stopping);
    }

    private async Task SleepUntilNextEvent(Task queueChanged, CancellationToken stopping)
    {
        var wakeAt = queue.NextDue is { } due && due < nextRoutine ? due : nextRoutine;
        var wait = wakeAt - time.GetUtcNow();

        if (wait > TimeSpan.Zero)
        {
            await Task.WhenAny(queueChanged, Task.Delay(wait, time, stopping));
        }
    }

    private static DateTimeOffset NextFullHour(DateTimeOffset now) =>
        now.AddTicks(TimeSpan.TicksPerHour - (now.Ticks % TimeSpan.TicksPerHour));

    private async Task InScope<TService>(Func<TService, Task> work) where TService : notnull
    {
        await using var scope = scopes.CreateAsyncScope();
        await work(scope.ServiceProvider.GetRequiredService<TService>());
    }
}
