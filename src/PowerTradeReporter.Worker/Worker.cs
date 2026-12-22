using Microsoft.Extensions.Options;
using PowerTradeReporter.Core.Config;
using PowerTradeReporter.Core.Trade;

namespace PowerTradeReporter.Worker;

public sealed class Worker(
    TradeExtractor tradeExtractor,
    IOptions<PowerTradeReporterConfig> configInterface,
    TimeProvider timeProvider,
    ILogger<Worker> logger) : BackgroundService
{
    private static readonly TimeSpan WorkerRetryDelay = TimeSpan.FromSeconds(10);
    private const int MaxConcurrentWorkers = 3;

    protected override async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        PowerTradeReporterConfig config = configInterface.Value;

        logger.LogInformation("Worker started. IntervalMinutes={IntervalMinutes}, MaxConcurrent={MaxConcurrent}", config.IntervalMinutes, MaxConcurrentWorkers);

        using PeriodicTimer timer = new PeriodicTimer(TimeSpan.FromMinutes(config.IntervalMinutes), timeProvider);

        List<Task> running = new List<Task>();
        try
        {
            do
            {
                running.RemoveAll(t => t.IsCompleted);

                if (running.Count >= MaxConcurrentWorkers)
                {
                    logger.LogWarning("Extraction for slot {Slot} was lost, backlog full ({Count}/{Max}).", timeProvider.GetLocalNow(), running.Count, MaxConcurrentWorkers);
                    continue;
                }

                DateTimeOffset scheduledAt = timeProvider.GetLocalNow();
                string extractId = Guid.NewGuid().ToString("N")[..8];
                running.Add(Task.Run(() => RunUntilSuccessAsync(extractId, scheduledAt, cancellationToken), CancellationToken.None));
            }
            while (await timer.WaitForNextTickAsync(cancellationToken));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { }

        await Task.WhenAll(running);
        logger.LogInformation("Worker stopped.");
    }

    private async Task RunUntilSuccessAsync(string extractId, DateTimeOffset scheduledExtractAt, CancellationToken cancellationToken)
    {
        using IDisposable? scope = logger.BeginScope(new Dictionary<string, object>
        {
            ["ExtractId"] = extractId,
            ["ScheduledAt"] = scheduledExtractAt
        });

        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                await tradeExtractor.RunAsync(scheduledExtractAt, cancellationToken, extractId);
                return;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Extract at {ScheduledAt} failed! Retrying in {Delay}.", scheduledExtractAt, WorkerRetryDelay);
                try { await Task.Delay(WorkerRetryDelay, timeProvider, cancellationToken); }
                catch (OperationCanceledException) { break; }
            }
        }

        logger.LogWarning("Extraction abandoned at shutdown. No CSV written for {ScheduledAt}.", scheduledExtractAt);
    }
}