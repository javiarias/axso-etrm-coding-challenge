using Axpo;
using Microsoft.Extensions.Logging;

namespace PowerTradeReporter.Core.Trade;

public sealed class TradeProvider : ITradeProvider
{
    private readonly IPowerService _powerService;
    private readonly int _maxAttempts;
    private readonly double _maxDelaySeconds;
    private readonly TimeSpan BaseRetryDelay;
    private readonly ILogger<TradeProvider> _logger;
    private readonly TimeSpan Timeout;

    public TradeProvider(IPowerService powerService, int maxAttempts, double maxDelaySeconds, ILogger<TradeProvider> logger)
    {
        _powerService = powerService;
        _maxAttempts = maxAttempts;
        _maxDelaySeconds = maxDelaySeconds;
        _logger = logger;

        Timeout = TimeSpan.FromSeconds(_maxDelaySeconds);
    }

    public async Task<IReadOnlyList<PowerTrade>> GetTradesAsync(DateOnly tradeDate, CancellationToken cancellationToken)
    {
        var dateTime = tradeDate.ToDateTime(TimeOnly.MinValue);

        for (int attempt = 1; ; attempt++)
        {
            try
            {
                var trades = await _powerService.GetTradesAsync(dateTime).WaitAsync(Timeout, cancellationToken);
                return trades.ToList();
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex) when (ex is PowerServiceException or TimeoutException && attempt < _maxAttempts)
            {
                var delay = TimeSpan.FromSeconds(Math.Min(Math.Pow(2, attempt - 1), _maxDelaySeconds));

                _logger.LogWarning(ex, "Attempt {Attempt}/{MaxAttempts} to retrieve trades failed for date {TradeDate}! Retrying in {Wait} s.", attempt, _maxAttempts, tradeDate, delay);
                await Task.Delay(delay, cancellationToken);
            }
        }
    }
}
