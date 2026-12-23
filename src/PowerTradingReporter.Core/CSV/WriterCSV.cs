using Microsoft.Extensions.Logging;
using PowerTradeReporter.Core.Trade;
using System.Globalization;
using System.Text;

namespace PowerTradeReporter.Core.CSV;


/// <summary>
/// Implementation of IWriterCSV that writes trade data into a CSV file
/// </summary>
public class WriterCSV : IWriterCSV
{
    private const string CSVHeader = "Local Time,Volume";

    // The format should cover most realistic values while also rendering them cleanly
    // Can be altered if more or less precision is required
    private const string VolumeFormat = "0.##############";


    private readonly string _outputPath;
    private readonly ILogger<WriterCSV> _logger;

    public static string GenerateFilename(DateTimeOffset extractTime)
    {
        return FormattableString.Invariant($"PowerPosition_{extractTime:yyyyMMdd_HHmm}.csv");
    }

    public WriterCSV(string outputPath, ILogger<WriterCSV> logger)
    {
        _outputPath = outputPath;
        _logger = logger;
    }

    public string Write(IReadOnlyList<HourlyPositionData> tradeData, DateTimeOffset extractTime, string? filepathOverwrite = null)
    {
        string fullOutputPath = filepathOverwrite ?? Path.GetFullPath(_outputPath);

        string filename = GenerateFilename(extractTime);
        string fullPath = Path.Combine(fullOutputPath, filename);

        // We make a temporary file to store data before transferring to the proper filepath, in case of any errors!
        string tempPath = Path.Combine(fullOutputPath, $"{filename}.{Guid.NewGuid():N}.tmp");

        // Rather than write directly to the file, we build the CSV in memory first and then write it to a file
        // This way we avoid any partial writes in case of an error
        StringBuilder csv = new StringBuilder();
        csv.AppendLine(CSVHeader);

        foreach(HourlyPositionData trade in tradeData)
        {
            string localTime = trade.LocalTime.ToString("HH:mm", CultureInfo.InvariantCulture);
            string tradeVolume = trade.TradeVolume.ToString(VolumeFormat, CultureInfo.InvariantCulture);

            csv.AppendLine($"{localTime},{tradeVolume}");
        }

        // Finally we try to write the CSV to the temporary file and, if successful, move it to the final destination
        try
        {
            Directory.CreateDirectory(fullOutputPath);
            File.WriteAllText(tempPath, csv.ToString(), new UTF8Encoding(false));

            File.Move(tempPath, fullPath, true);


            if (File.Exists(fullPath))
            {
                // If two extracts have the same timestamp, to comply with requirement 4, we overwrite the previous version
                // Personally, I would append a suffix (_1, _2...), but I'd rather be on the safe side and stick to the requirements
                _logger.LogWarning("Overwriting the existing extract {path}.", fullPath);
            }

            _logger.LogInformation("CSV was written to {path}", fullPath);
            return fullPath;
        }
        catch
        {
            // We catch any possible errors while making the path AND while deleting the temporary file after catching an error
            try
            {
                File.Delete(tempPath);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not delete the temporary file {temporary file path}.", tempPath);
            }
            throw;
        }
        finally
        {
            if (File.Exists(tempPath))
                File.Delete(tempPath);
        }
    }
}
