using Microsoft.Extensions.Logging.Abstractions;
using PowerTradeReporter.Core.CSV;
using PowerTradeReporter.Core.Trade;

namespace PowerTradeReporter.Test;

public class CSVTest : IDisposable
{
    private readonly WriterCSV _testWriterCSV;
    private readonly string _tempPath;
    private readonly DateTimeOffset _testDateTime;


    public CSVTest()
    {
        _tempPath = Path.Combine(Path.GetTempPath(), "testCSV_" + Guid.NewGuid());
        _testWriterCSV = new WriterCSV(_tempPath, NullLogger<WriterCSV>.Instance);
        _testDateTime = new DateTimeOffset(2026, 1, 1, 1, 1, 1, TimeSpan.Zero);

        Directory.CreateDirectory(_tempPath);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempPath))
            Directory.Delete(_tempPath, true);
    }

    private static IReadOnlyList<HourlyPositionData> ExampleTrades()
    {
        return Enumerable.Range(0, 24).Select(
            i => new HourlyPositionData(TimeOnly.FromTimeSpan(TimeSpan.FromHours((23 + i) % 24)), i + 1))
            .ToArray();
    }


    [Fact]
    public void CSV_HeaderCorrect()
    {
        string path = _testWriterCSV.Write(ExampleTrades(), _testDateTime);
        string[] lines = File.ReadAllLines(path);

        Assert.Equal("Local Time,Volume", lines[0]);
    }


    [Fact]
    public void CSV_TimeFormatCorrect()
    {
        string path = _testWriterCSV.Write(ExampleTrades(), _testDateTime);
        string[] lines = File.ReadAllLines(path);

        Assert.Equal(25, lines.Length);

        for (int i = 0; i < 24; i++)
        {
            string expectedTime = TimeOnly.FromTimeSpan(TimeSpan.FromHours((23 + i) % 24)).ToString("HH:mm");
            Assert.StartsWith($"{expectedTime}", lines[i + 1]);
        }
    }


    [Fact]
    public void CSV_FilenameCorrect()
    {
        string path = _testWriterCSV.Write(ExampleTrades(), new DateTimeOffset(2026, 10, 3, 13, 2, 8, TimeSpan.Zero));

        Assert.Equal("PowerPosition_20261003_1302.csv", Path.GetFileName(path));
    }


    [Fact]
    public void CSV_FilepathCorrect()
    {
        string path = _testWriterCSV.Write(ExampleTrades(), _testDateTime);

        Assert.Equal(_tempPath, Path.GetDirectoryName(path));
        Assert.True(File.Exists(path));
    }

    [Fact]
    public void CSV_TempFilesCleared()
    {
        string path = _testWriterCSV.Write(ExampleTrades(), _testDateTime);

        string[] files = Directory.GetFiles(_tempPath);
        Assert.Single(files);
        Assert.Equal(".csv", Path.GetExtension(files[0]));
    }


    [Fact]
    public void CSV_25ResultsAutumnDST()
    {
        var trades = new List<HourlyPositionData>
        {
            new(new TimeOnly(23, 0), 5), new(new TimeOnly(0, 0),  5),
            new(new TimeOnly(1, 0),  15), new(new TimeOnly(1, 0),  25),
        };

        for (int i = 2; i <= 22; i++)
        {
            trades.Add(new HourlyPositionData(new TimeOnly(i, 0), 5));
        }

        string path = _testWriterCSV.Write(trades, _testDateTime);
        string[] lines = File.ReadAllLines(path);

        Assert.Equal(26, lines.Length);
        Assert.Contains("01:00,15", lines);
        Assert.Contains("01:00,25", lines);

        int id1 = Array.IndexOf(lines, "01:00,15");
        int id2 = Array.IndexOf(lines, "01:00,25");
        Assert.Equal(id1 + 1, id2);
    }

    [Fact]
    public void CSV_23ResultsSpringDST()
    {
        var trades = new List<HourlyPositionData>
        {
            new(new TimeOnly(23, 0), 5), new(new TimeOnly(0, 0),  5)
        };

        for (var h = 2; h <= 22; h++)
            trades.Add(new HourlyPositionData(new TimeOnly(h, 0), 5));

        var lines = File.ReadAllLines(_testWriterCSV.Write(trades, _testDateTime));

        Assert.Equal(24, lines.Length);
        Assert.DoesNotContain(lines, l => l.StartsWith("01:00"));
        Assert.Contains(lines, l => l.StartsWith("02:00"));
    }
}
