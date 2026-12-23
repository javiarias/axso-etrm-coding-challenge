using PowerTradeReporter.Core.Trade;

namespace PowerTradeReporter.Core.CSV;



/// <summary>
/// Interface for writing trade data into a CSV file
/// </summary>
public interface IWriterCSV
{
    string Write(IReadOnlyList<HourlyPositionData> tradeData, DateTimeOffset extractTime, string? filepathOverwrite = null);
}
