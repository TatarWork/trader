using Microsoft.Extensions.Options;
using TraderBot.Application.Indicators;
using TraderBot.Domain.Configuration;
using TraderBot.Domain.Models;

namespace TraderBot.Tests.Indicators;

public class SetupZoneTests
{
    private static readonly ISetupZone Zone = new SetupZone(Options.Create(new IndicatorSettings { RsiLongMax = 60m }));

    private static IndicatorSnapshot Snap(decimal? rsi) => new(DateTime.UtcNow, 100m, Rsi: rsi);

    [Fact]
    public void RsiBelow60_ReturnsInZone() => Assert.True(Zone.Evaluate(Snap(45m)).InZone);

    [Fact]
    public void RsiAbove60_ReturnsFalse()
    {
        var result = Zone.Evaluate(Snap(65m));
        Assert.False(result.InZone);
        Assert.Contains("RSI", result.Reason);
    }

    [Fact]
    public void RsiAt60_ReturnsFalse() => Assert.False(Zone.Evaluate(Snap(60m)).InZone);

    [Fact]
    public void RsiNull_ReturnsFalse()
    {
        var result = Zone.Evaluate(Snap(null));
        Assert.False(result.InZone);
        Assert.Contains("not ready", result.Reason);
    }
}
