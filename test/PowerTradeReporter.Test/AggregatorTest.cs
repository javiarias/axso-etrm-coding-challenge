using Axpo;
using Microsoft.Extensions.Logging.Abstractions;
using PowerTradeReporter.Core.Trade;

namespace PowerTradeReporter.Test;

public class AggregatorTest
{
    private static readonly TimeZoneInfo Timezone = TimeZoneInfo.FindSystemTimeZoneById("Europe/London");
    private readonly TradeAggregator _testAggregator = new TradeAggregator(Timezone, NullLogger<TradeAggregator>.Instance);

    [Fact]
    public void Aggregator_24ResultsNormalDay()
    {
        PowerTrade[] trades = new[] { PowerTrade.Create(new DateTime(2026, 1, 1), 24) };

        IReadOnlyList<HourlyPositionData> result = _testAggregator.Aggregate(trades, new DateOnly(2026, 1, 1));

        Assert.Equal(24, result.Count);
    }

    // Test to check that Autumn DST properly returns two 1 AM slots
    [Fact]
    public void Aggregator_25ResultsAutumnDST()
    {
        PowerTrade[] trades = new[] { PowerTrade.Create(new DateTime(2026, 10, 25), 25) };

        IReadOnlyList<HourlyPositionData> result = _testAggregator.Aggregate(trades, new DateOnly(2026, 10, 25));

        Assert.Equal(25, result.Count);
        IEnumerable<HourlyPositionData> oneAm = result.Where(r => r.LocalTime == new TimeOnly(1, 0)).ToList();
        Assert.Equal(2, oneAm.Count());
    }

    // Test to check that Spring DST properly skips the 1 AM slot and does the 2 AM slot
    [Fact]
    public void Aggregator_23ResultsSpringDST()
    {
        PowerTrade[] trades = new[] { PowerTrade.Create(new DateTime(2026, 3, 29), 23) };

        IReadOnlyList<HourlyPositionData> result = _testAggregator.Aggregate(trades, new DateOnly(2026, 3, 29));

        Assert.Equal(23, result.Count);
        Assert.DoesNotContain(new TimeOnly(1, 0), result.Select(r => r.LocalTime));
        Assert.Contains(new TimeOnly(2, 0), result.Select(r => r.LocalTime));
    }

    [Fact]
    public void Aggregator_StartsPreviousDay23H()
    {
        PowerTrade[] trades = new[] { PowerTrade.Create(new DateTime(2026, 1, 1), 24) };

        IReadOnlyList<HourlyPositionData> result = _testAggregator.Aggregate(trades, new DateOnly(2026, 1, 1));

        Assert.Equal(new TimeOnly(23, 0), result[0].LocalTime);
    }

    [Fact]
    public void Aggregator_FinishesNextDay22H()
    {
        PowerTrade[] trades = new[] { PowerTrade.Create(new DateTime(2026, 1, 1), 24) };

        IReadOnlyList<HourlyPositionData> result = _testAggregator.Aggregate(trades, new DateOnly(2026, 1, 1));

        Assert.Equal(new TimeOnly(22, 0), result[23].LocalTime);
    }

    [Fact]
    public void Aggregator_ResultsSorted()
    {
        PowerTrade[] trades = new[] { PowerTrade.Create(new DateTime(2026, 1, 1), 24) };

        IReadOnlyList<HourlyPositionData> result = _testAggregator.Aggregate(trades, new DateOnly(2026, 1, 1));

        TimeOnly[] expected = new TimeOnly[]
        {
            new TimeOnly(23, 0), new TimeOnly(0, 0),  new TimeOnly(1, 0),  new TimeOnly(2, 0),
            new TimeOnly(3, 0),  new TimeOnly(4, 0),  new TimeOnly(5, 0),  new TimeOnly(6, 0),
            new TimeOnly(7, 0),  new TimeOnly(8, 0),  new TimeOnly(9, 0),  new TimeOnly(10, 0),
            new TimeOnly(11, 0), new TimeOnly(12, 0), new TimeOnly(13, 0), new TimeOnly(14, 0),
            new TimeOnly(15, 0), new TimeOnly(16, 0), new TimeOnly(17, 0), new TimeOnly(18, 0),
            new TimeOnly(19, 0), new TimeOnly(20, 0), new TimeOnly(21, 0), new TimeOnly(22, 0),
        };

        Assert.Equal(expected, result.Select(r => r.LocalTime).ToArray());
    }
}
