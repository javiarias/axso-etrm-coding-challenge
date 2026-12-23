using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;
using PowerTradeReporter.Core.Config;
using PowerTradeReporter.Core.CSV;
using PowerTradeReporter.Core.Trade;
using PowerTradeReporter.WorkerProgram;
using System.Diagnostics;

namespace PowerTradeReporter.Test;

public class WorkerTest
{
    private static readonly DateTime TestTime = new(2026, 10, 25, 0, 0, 0);

    // Test that the worker respects the MaxConcurrentWorkers limit and logs a warning when the backlog is full.
    [Fact]
    public async Task Worker_MaxConcurrentTest()
    {
        BadTradeProvider badProvider = new BadTradeProvider();


        FakeTimeProvider timeProvider = new FakeTimeProvider(TestTime);
        Worker worker = NewTestWorker(timeProvider, badProvider, out var logger);

        await worker.StartAsync(default);

        int concurrent = 0;
        while(concurrent < Worker.MaxConcurrentWorkers)
        {
            concurrent++;
            await AddDelay(() => badProvider.ConcurrentCalls >= concurrent);
            timeProvider.Advance(TimeSpan.FromMinutes(1));
        }
        await AddDelay(() => logger.Collector.GetSnapshot().Any(r => r.Message.Contains("backlog full")));

        await worker.StopAsync(default);

        Assert.Equal(Worker.MaxConcurrentWorkers, badProvider.ConcurrentCalls);

        FakeLogRecord log = Assert.Single(logger.Collector.GetSnapshot(), r => r.Message.Contains("backlog full"));
        Assert.Equal(LogLevel.Warning, log.Level);
        Assert.Contains($"({Worker.MaxConcurrentWorkers}/{Worker.MaxConcurrentWorkers})", log.Message);
    }

    // Test that the worker logs a warning when an extraction is canceled due to no trades being available.
    [Fact]
    public async Task Worker_ExtractionCancel()
    {
        BadTradeProvider badProvider = new BadTradeProvider();


        FakeTimeProvider timeProvider = new FakeTimeProvider(TestTime);
        Worker worker = NewTestWorker(timeProvider, badProvider, out var logger);

        await worker.StartAsync(default);

        await AddDelay(() => logger.Collector.GetSnapshot().Any(r => r.Message.Contains("Extraction abandoned")));

        await worker.StopAsync(default);

        FakeLogRecord log = Assert.Single(logger.Collector.GetSnapshot(), r => r.Message.Contains("Extraction abandoned"));
        Assert.Equal(LogLevel.Warning, log.Level);
        Assert.Contains("No CSV", log.Message);
    }


    // Test worker constructor with a fake trade provider and logger
    private static Worker NewTestWorker(FakeTimeProvider timeProvider, ITradeProvider tradeService, out FakeLogger<Worker> logger)
    {
        TradeAggregator aggregator = new TradeAggregator(TimeZoneInfo.Utc, NullLogger<TradeAggregator>.Instance);
        TradeExtractor extractor = new TradeExtractor(new TestCSV(), tradeService, aggregator, NullLogger<TradeExtractor>.Instance);

        logger = new FakeLogger<Worker>();

        return new Worker(extractor, new PowerTradeReporterConfig { IntervalMinutes = 1, OutputPath = "/test", MaxRetryAttempts = 3 }, timeProvider, logger);
    }



    // Helper function to add fake delays to the tests
    private static async Task AddDelay(Func<bool> condition, int timeoutMs = 3000)
    {
        Stopwatch stopwatch = Stopwatch.StartNew();
        while (!condition() && stopwatch.ElapsedMilliseconds < timeoutMs)
            await Task.Delay(10);
    }

    // Helper TradeProvider to provide bad results
    private sealed class BadTradeProvider : ITradeProvider
    {
        private int _concurrentCalls;
        public int ConcurrentCalls => Volatile.Read(ref _concurrentCalls);

        public async Task<IReadOnlyList<Axpo.PowerTrade>> GetTradesAsync(DateOnly tradingDay, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _concurrentCalls);

            await Task.Delay(Timeout.Infinite, cancellationToken);

            return Array.Empty<Axpo.PowerTrade>();
        }
    }

    // Fake CSV writer to avoid writing files during tests
    private sealed class TestCSV : IWriterCSV
    {
        public string Write(IReadOnlyList<HourlyPositionData> tradeData, DateTimeOffset extractTime, string? filepathOverwrite = null) => Path.Combine(Path.GetTempPath(), "test.csv");
    }
}