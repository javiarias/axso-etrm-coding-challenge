using PowerTradeReporter.Core.Trade;

namespace PowerTradeReporter.Core.CSV;

public interface IWriterCSV
{
    string Write(IReadOnlyList<HourlyPositionData> tradeData, DateTimeOffset extractTime);
}
