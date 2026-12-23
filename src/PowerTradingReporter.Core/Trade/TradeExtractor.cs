using Microsoft.Extensions.Logging;
using PowerTradeReporter.Core.CSV;
using System.Diagnostics;

namespace PowerTradeReporter.Core.Trade;

/// <summary>
/// Extracts trade data from the injected ITradeProvider, sends it to TradeAggregator to aggregarte, and writes it to a CSV file using WriterCSV.
/// </summary>
public sealed class TradeExtractor
{
    private readonly ITradeProvider _tradeService;
    private readonly TradeAggregator _tradeAggregator;
    private readonly IWriterCSV _csvWriter;
    private readonly ILogger<TradeExtractor> _logger;

    public TradeExtractor(IWriterCSV csvWriter, ITradeProvider tradeService, TradeAggregator aggregator, ILogger<TradeExtractor> logger)
    {
        _csvWriter = csvWriter;
        _tradeService = tradeService;
        _tradeAggregator = aggregator;
        _logger = logger;
    }

    public async Task RunAsync(DateTimeOffset extractTime, CancellationToken cancellationToken, string? extractID = null)
    {
        var stopwatch = Stopwatch.StartNew();

        if (extractID == null)
            extractID = Guid.NewGuid().ToString("N")[..8];

        using IDisposable? scope = _logger.BeginScope(new Dictionary<string, object>
        {
            ["ExtractID"] = extractID
        });

        DateOnly tradeDate = DateOnly.FromDateTime(extractTime.AddHours(1).DateTime).AddDays(1);

        _logger.LogInformation("Beginning extract for date {TradeDate:yyyy-MM-dd} at local time {ExtractTime:HH:mm:ss}", tradeDate, extractTime);

        // I'd rather keep this as the only await necessary, to have more control over the process
        List<Axpo.PowerTrade> trades = (await _tradeService.GetTradesAsync(tradeDate, cancellationToken)).ToList();

        // Here I chose to proceed with writing even if the aggregator fails, as the file could still hold some data, even if incomplete
        // Still, I log a warning with the reason on why it failed as well
        IReadOnlyList<HourlyPositionData> hourlyPositions = new List<HourlyPositionData>();
        try
        {
            hourlyPositions = _tradeAggregator.Aggregate(trades, tradeDate);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning("Aggregator error with trades on {TradeDate:yyyy-MM-dd}! Reason: {Message}", tradeDate, ex.Message);
        }

        var path = _csvWriter.Write(hourlyPositions, extractTime);

        _logger.LogInformation("Extract for date {TradeDate:yyyy-MM-dd} was completed in {TimeMs} ms! {TradeCount} trade(s) and {PositionsCount} hourly position(s) written to {CsvPath}",
            tradeDate, stopwatch.ElapsedMilliseconds, trades.Count, hourlyPositions.Count, path);
    }


}
