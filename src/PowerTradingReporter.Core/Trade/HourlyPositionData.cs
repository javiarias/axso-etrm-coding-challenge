namespace PowerTradeReporter.Core.Trade;

/// <summary>
/// Data for each hourly position, with its timestamp and total volume.
/// </summary>
public sealed record HourlyPositionData(TimeOnly LocalTime, double TradeVolume);