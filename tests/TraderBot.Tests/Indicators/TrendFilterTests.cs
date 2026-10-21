using TraderBot.Application.Indicators;
using TraderBot.Domain.Models;

namespace TraderBot.Tests;

public class TrendFilterTests
{
    private static readonly ITrendFilter Filter = new TrendFilter();

    private static IndicatorSnapshot Snap(decimal close, decimal? emaFast) =>
        new(DateTime.UtcNow, close, null, null, null, null, emaFast, null);

    [Fact]
    public void AboveEma_ReturnsTrue() => Assert.True(Filter.IsUptrend(Snap(100m, 99m)));

    [Fact]
    public void BelowEma_ReturnsFalse() => Assert.False(Filter.IsUptrend(Snap(98m, 99m)));

    [Fact]
    public void EmaNull_ReturnsFalse() => Assert.False(Filter.IsUptrend(Snap(100m, null)));
}
