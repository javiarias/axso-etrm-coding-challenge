namespace PowerTradeReporter.Core.Trade;

/// <summary>
/// Interface for providing trade data from the injected IPowerService.
/// </summary>
public interface ITradeProvider
{
    Task<IReadOnlyList<Axpo.PowerTrade>> GetTradesAsync(DateOnly tradingDay, CancellationToken cancellationToken);
}
