using Axpo;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PowerTradeReporter.Core.Trade;

namespace PowerTradeReporter.Test;

public class TradeProviderTest
{
    private static readonly DateTime TestDateTime = new(2026, 1, 25, 0, 0, 0);

    [Fact]
    public async Task TradesAsync_FirstSuccessTest()
    {
        Mock<IPowerService> fakePowerService = new Mock<IPowerService>();
        PowerTrade[] expectedResult = new[] { PowerTrade.Create(TestDateTime, 24) };

        fakePowerService.Setup(s => s.GetTradesAsync(It.IsAny<DateTime>())).ReturnsAsync(expectedResult);

        TradeProvider testProvider = new TradeProvider(fakePowerService.Object, 3, 0, NullLogger<TradeProvider>.Instance);

        IReadOnlyList<PowerTrade> result = await testProvider.GetTradesAsync(DateOnly.FromDateTime(TestDateTime), CancellationToken.None);

        Assert.Equal(expectedResult, result);

        fakePowerService.Verify(s => s.GetTradesAsync(It.IsAny<DateTime>()), Times.Once);
    }

    [Fact]
    public async Task TradesAsync_RetryOnFail()
    {
        Mock<IPowerService> fakePowerService = new Mock<IPowerService>();
        PowerTrade[] expectedResult = new[] { PowerTrade.Create(TestDateTime, 24) };

        fakePowerService.SetupSequence(s => s.GetTradesAsync(It.IsAny<DateTime>()))
            .ThrowsAsync(new PowerServiceException("1"))
            .ThrowsAsync(new PowerServiceException("2"))
            .ThrowsAsync(new PowerServiceException("3"))
            .ThrowsAsync(new PowerServiceException("4"))
            .ReturnsAsync(expectedResult);

        TradeProvider testProvider = new TradeProvider(fakePowerService.Object, 5, 0, NullLogger<TradeProvider>.Instance);

        IReadOnlyList<PowerTrade> result = await testProvider.GetTradesAsync(DateOnly.FromDateTime(TestDateTime), CancellationToken.None);

        Assert.Equal(expectedResult, result);

        fakePowerService.Verify(s => s.GetTradesAsync(It.IsAny<DateTime>()), Times.Exactly(5));
    }

    [Fact]
    public async Task TradesAsync_AllFail()
    {
        Mock<IPowerService> fakePowerService = new Mock<IPowerService>();
        fakePowerService.Setup(s => s.GetTradesAsync(It.IsAny<DateTime>())).ThrowsAsync(new PowerServiceException("nope!!"));

        TradeProvider testProvider = new TradeProvider(fakePowerService.Object, 5, 0, NullLogger<TradeProvider>.Instance);

        await Assert.ThrowsAsync<PowerServiceException>(() => testProvider.GetTradesAsync(DateOnly.FromDateTime(TestDateTime), CancellationToken.None));

        fakePowerService.Verify(s => s.GetTradesAsync(It.IsAny<DateTime>()), Times.Exactly(5));
    }

    [Fact]
    public async Task TradesAsync_ServiceTimeOut()
    {
        Mock<IPowerService> fakePowerService = new Mock<IPowerService>();
        fakePowerService.Setup(s => s.GetTradesAsync(It.IsAny<DateTime>())).Returns(async () => { await Task.Delay(Timeout.Infinite); return Array.Empty<PowerTrade>(); });

        TradeProvider testProvider = new TradeProvider(fakePowerService.Object, 5, 0, NullLogger<TradeProvider>.Instance);

        await Assert.ThrowsAsync<TimeoutException>(() => testProvider.GetTradesAsync(DateOnly.FromDateTime(TestDateTime), CancellationToken.None));
    }
}