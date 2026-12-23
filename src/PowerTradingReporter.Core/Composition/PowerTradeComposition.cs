using Microsoft.Extensions.Logging;
using PowerTradeReporter.Core.Trade;
using Axpo;
using PowerTradeReporter.Core.CSV;


namespace PowerTradeReporter.Core.Composition;

/// <summary>
/// Contains factory methods for creating instances of the core components of the PowerTradeReporter application, as well as a method for retrieving timezone information.
/// </summary>
public static class PowerTradeComposition
{
    public static TimeZoneInfo GetTimeZone(string timeZoneId)
    {
        return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
    }

    public static TradeExtractor NewTradeExtractor(IWriterCSV writerCSV, ITradeProvider tradeProvider, TradeAggregator tradeAggregator, ILoggerFactory loggerFactory)
    {
        return new TradeExtractor(writerCSV, tradeProvider, tradeAggregator, loggerFactory.CreateLogger<TradeExtractor>());
    }

    public static TradeAggregator NewAggregator(TimeZoneInfo timeZone, ILoggerFactory loggerFactory)
    {
        return new TradeAggregator(timeZone, loggerFactory.CreateLogger<TradeAggregator>());
    }

    public static ITradeProvider NewTradeProvider(int maxAttempts, double maxDelaySeconds, ILoggerFactory loggerFactory)
    {
        return new TradeProvider(new PowerService(), maxAttempts, maxDelaySeconds, loggerFactory.CreateLogger<TradeProvider>());
    }

    public static IWriterCSV NewWriterCSV(string outputPath, ILoggerFactory loggerFactory)
    {
        return new WriterCSV(outputPath, loggerFactory.CreateLogger<WriterCSV>());
    }
}
