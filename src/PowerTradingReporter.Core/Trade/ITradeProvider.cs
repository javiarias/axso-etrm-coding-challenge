namespace PowerTradeReporter.Core.Trade;

public interface ITradeProvider
{
    Task<IReadOnlyList<Axpo.PowerTrade>> GetTradesAsync(DateOnly tradingDay, CancellationToken cancellationToken);
}
