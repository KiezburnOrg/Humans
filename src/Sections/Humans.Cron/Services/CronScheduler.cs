using Humans.Base.Authorization;
using Humans.Base.Interfaces;
using Humans.Cron.Domain;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NodaTime;

namespace Humans.Cron.Services;

/// <summary>
/// The clock: starts each scheduled job when its cron falls due (UTC). Database migrations finish in
/// <c>StartingAsync</c>, before this starts.
/// </summary>
internal sealed class CronScheduler(
    CronJobs jobs,
    CronRunner runner,
    IServiceScopeFactory scopes,
    ISystemCallerScope systemCaller,
    ISectionSwitches switches,
    IClock clock,
    ILogger<CronScheduler> logger) : BackgroundService
{
    private IReadOnlySet<string> _switchedOff = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    /// <summary>Wakes at least this often, so a clock change cannot leave the loop asleep past a due job.</summary>
    private static readonly Duration LongestSleep = Duration.FromMinutes(10);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var caller = systemCaller.Enter(nameof(CronScheduler));
        // One cutoff for catch-up and the schedule, so a due time during start-up falls to exactly one of them.
        var cutoff = clock.GetCurrentInstant();
        await StartUpAsync(cutoff, stoppingToken);

        var next = jobs.Scheduled
            .Select(j => (Job: j, At: j.NextAfter(cutoff)))
            .Where(x => x.At is not null)
            .ToDictionary(x => x.Job, x => x.At!.Value);
        logger.LogInformation("Cron scheduled {Count} job(s)", next.Count);

        while (!stoppingToken.IsCancellationRequested)
        {
            var now = clock.GetCurrentInstant();
            var due = next.Where(x => x.Value <= now).Select(x => x.Key).ToList();
            foreach (var job in await ExceptSwitchedOffAsync(due, stoppingToken))
                runner.TryStart(job, CronRunTrigger.Schedule);
            foreach (var job in due)
            {
                if (job.NextAfter(now) is { } at)
                    next[job] = at;
                else
                    next.Remove(job);
            }

            if (next.Count == 0)
            {
                await Task.Delay(Timeout.Infinite, stoppingToken);
                return;
            }

            var sleep = Duration.Min(next.Values.Min() - clock.GetCurrentInstant(), LongestSleep);
            if (sleep > Duration.Zero)
                await Task.Delay(sleep.ToTimeSpan(), stoppingToken);
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await base.StopAsync(cancellationToken);
        await runner.WaitForRunsAsync(cancellationToken);
    }

    /// <summary>Closes runs a previous process died in, then runs once each job whose schedule fell due while it was down.</summary>
    private async Task StartUpAsync(Instant cutoff, CancellationToken ct)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var cron = scope.ServiceProvider.GetRequiredService<ICronService>();
            await cron.CloseInterruptedRunsAsync(ct);
            foreach (var job in await ExceptSwitchedOffAsync(await cron.GetMissedAsync(cutoff, ct), ct))
            {
                logger.LogInformation("Cron job {JobId} fell due while the app was down; running it now", job.Id);
                runner.TryStart(job, CronRunTrigger.CatchUp);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            logger.LogError(ex, "Cron could not catch up on missed runs; the schedule carries on");
        }
    }

    private async Task<IReadOnlyList<CronJob>> ExceptSwitchedOffAsync(IReadOnlyList<CronJob> due, CancellationToken ct)
    {
        if (due.Count == 0)
            return due;

        try
        {
            _switchedOff = await switches.GetSwitchedOffAsync(ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            // The last known set stands, so a failed read neither stops the clock nor wakes a switched-off section.
            logger.LogError(ex, "Cron could not read which sections are switched off");
        }

        return [.. CronJobs.ExceptSwitchedOff(due, _switchedOff)];
    }
}
