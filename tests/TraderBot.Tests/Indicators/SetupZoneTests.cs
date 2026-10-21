using Microsoft.Extensions.Options;
using TraderBot.Application.Indicators;
using TraderBot.Domain.Configuration;
using TraderBot.Domain.Enums;
using TraderBot.Domain.Models;

namespace TraderBot.Tests;

public class SetupZoneTests
{
    private static readonly ISetupZone Zone = new SetupZone(Options.Create(new IndicatorSettings
    {
        RsiLongMin = 30m,
        RsiLongMax = 50m
    }));

    private static IndicatorSnapshot Snap(decimal rsi, decimal? hist) =>
        new(DateTime.UtcNow, 100m, rsi, 0.1m, 0.05m, hist, null, null);

    [Fact]
    public void RsiInZoneAndMacdRising_ReturnsInZone()
    {
        var result = Zone.Evaluate(Snap(45m, 0.05m), Snap(45m, 0.01m));
        Assert.True(result.InZone);
        Assert.Equal(TradePhase.Continuation, result.Phase);
    }

    [Fact]
    public void RsiAboveZone_ReturnsFalse()
    {
        var result = Zone.Evaluate(Snap(60m, 0.05m), Snap(60m, 0.01m));
        Assert.False(result.InZone);
        Assert.Contains("RSI", result.Reason);
    }

    [Fact]
    public void MacdHistogramFalling_ReturnsFalse()
    {
        var result = Zone.Evaluate(Snap(45m, 0.01m), Snap(45m, 0.05m));
        Assert.False(result.InZone);
        Assert.Contains("MACD", result.Reason);
    }

    [Fact]
    public void MacdCrossesZero_ReturnsCorrectionPhase()
    {
        var result = Zone.Evaluate(Snap(45m, 0.02m), Snap(45m, -0.02m));
        Assert.True(result.InZone);
        Assert.Equal(TradePhase.Correction, result.Phase);
    }

    [Fact]
    public void RsiAbove55_ReturnsImpulsePhase()
    {
        // RSI 50 верхняя граница зоны, но для Impulse нужно >=55, а зона 30-50
        // Используем расширенную зону для теста
        var wideZone = new SetupZone(Options.Create(new IndicatorSettings { RsiLongMin = 30m, RsiLongMax = 60m }));
        var result = wideZone.Evaluate(Snap(56m, 0.05m), Snap(56m, 0.01m));
        Assert.True(result.InZone);
        Assert.Equal(TradePhase.Impulse, result.Phase);
    }
}
