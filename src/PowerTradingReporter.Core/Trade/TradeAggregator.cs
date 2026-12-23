using Axpo;
using Microsoft.Extensions.Logging;

namespace PowerTradeReporter.Core.Trade;

/// <summary>
/// Aggregates the data extracted by TradeExtractor into hourly positions and their total sum
/// </summary>
public sealed class TradeAggregator
{
    private readonly TimeZoneInfo _timeZone;
    private readonly ILogger<TradeAggregator> _logger;

    public TradeAggregator(TimeZoneInfo timeZone, ILogger<TradeAggregator> logger)
    {
        _timeZone = timeZone;
        _logger = logger;
    }

    public IReadOnlyList<HourlyPositionData> Aggregate(IReadOnlyList<PowerTrade> trades, DateOnly tradeDate)
    {
        List<PowerTrade>? tradeList = trades?.ToList();

        if(tradeList == null)
            tradeList = new List<PowerTrade>();


        // While weird, it could happen that a given date has no trades or no positions
        // Rather than JUST output an empty file, we also throw an exception and log it as a warning
        if (tradeList.Count == 0)
            throw new InvalidOperationException($"No trades returned for {tradeDate:yyyy-MM-dd}.");
        if (tradeList.All(t => t.Periods.Length == 0))
            throw new InvalidOperationException($"Trades for {tradeDate:yyyy-MM-dd} contain no periods.");


        // To account for daylight savings adding or skipping an hour, I calculate the total hours between 23:00 of the previous day and 23:00 of the current day, in UTC
        // We'll then turn these UTC times into local times given the timezone (supposed to be Europe/London, but it doesn't hurt to provide an option)

        DateTime startTimeUtc = TimeZoneInfo.ConvertTimeToUtc(tradeDate.AddDays(-1).ToDateTime(new TimeOnly(23, 0)), _timeZone);

        DateTime endTimeUtc = TimeZoneInfo.ConvertTimeToUtc(tradeDate.ToDateTime(new TimeOnly(23, 0)), _timeZone);

        int totalHours = (int)(endTimeUtc - startTimeUtc).TotalHours;

        double[] hourlyVolumes = new double[totalHours];

        foreach (PowerTrade trade in tradeList)
        {
            foreach (PowerPeriod period in trade.Periods)
            {
                int hourIndex = period.Period - 1;
                if(hourIndex < 0 || hourIndex >= totalHours)
                    throw new InvalidOperationException($"Period {period.Period} is out of range for trade date {tradeDate:yyyy-MM-dd}.");

                hourlyVolumes[hourIndex] += period.Volume;
            }
        }

        List<HourlyPositionData> ret = new List<HourlyPositionData>(totalHours);

        for (int i = 0; i < totalHours; i++)
        {
            DateTime utcTime = startTimeUtc.AddHours(i);
            TimeOnly localTime = TimeOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(utcTime, _timeZone));

            ret.Add(new HourlyPositionData(localTime, hourlyVolumes[i]));
        }

        return ret;
    }
}
