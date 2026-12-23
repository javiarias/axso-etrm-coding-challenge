using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PowerTradeReporter.Core.CSV;
using PowerTradeReporter.Core.Trade;

namespace PowerTradeReporter.Test;

public class ExtractorTest
{
    [Fact]
    public async Task Extractor_ExceptionOnProviderFail()
    {
        Mock<ITradeProvider> mockTradeService = new Mock<ITradeProvider>();

        mockTradeService.Setup(s => s.GetTradesAsync(It.IsAny<DateOnly>(), It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("fail!!!"));

        Mock<IWriterCSV> csvWriter = new Mock<IWriterCSV>();
        TradeExtractor extractor = new TradeExtractor(csvWriter.Object, mockTradeService.Object,
            new TradeAggregator(
                TimeZoneInfo.FindSystemTimeZoneById("Europe/London"),
                NullLogger<TradeAggregator>.Instance),
            NullLogger<TradeExtractor>.Instance);

        DateTimeOffset fakeDate = new DateTimeOffset(2026, 3, 3, 3, 0, 0, TimeSpan.FromHours(1));

        await Assert.ThrowsAsync<InvalidOperationException>(() => extractor.RunAsync(fakeDate, CancellationToken.None));

        csvWriter.Verify(w => w.Write(It.IsAny<IReadOnlyList<HourlyPositionData>>(), fakeDate), Times.Never);
    }
}
