using Microsoft.Extensions.Options;
using TraderBot.Application.Indicators;
using TraderBot.Domain.Configuration;
using TraderBot.Domain.Models;
using Xunit;

namespace TraderBot.Tests.Indicators;

public class EntryTriggerTests
{
    private static readonly IEntryTrigger Trigger = new EntryTrigger(Options.Create(new IndicatorSettings
    {
        RsiFastPeriod = 7,
        RsiOversoldThreshold = 25m,
        BbPeriod = 20,
        BbStdDevMultiplier = 2m,
        VolumeAvgPeriod = 20,
        VolumeMultiplier = 1.5m
    }));

    private static Candle Bar(
        decimal open, decimal close, decimal high, decimal low, long volume, int minOffset) =>
        new(DateTime.UtcNow.AddMinutes(minOffset), open, high, low, close, volume, true);

    private static IndicatorSnapshot Snap(
        decimal close, decimal? rsiFast, decimal? bbLower, decimal? vwap) =>
        new(DateTime.UtcNow, close, RsiFast: rsiFast, BbLower: bbLower, Vwap: vwap);

    private static List<Candle> BuildWindow(
        decimal currentOpen, decimal currentClose, decimal currentHigh, decimal currentLow, long currentVolume)
    {
        var window = new List<Candle>();
        for (int i = 0; i < 20; i++)
            window.Add(Bar(100m, 100m, 101m, 99m, 1000, i * 5));
        window.Add(Bar(currentOpen, currentClose, currentHigh, currentLow, currentVolume, 100));
        return window;
    }

    [Fact]
    public void AllConditionsMet_Triggers()
    {
        var window = BuildWindow(99.8m, 99.95m, 100m, 99.5m, 2000);
        var current = Snap(99.95m, 20m, 100m, 100.5m);
        var result = Trigger.TryDetect(window, current);
        Assert.True(result.Triggered, result.Reason);
        Assert.Equal(99.95m, result.EntryPrice);
    }

    [Fact]
    public void RsiNotOversold_Rejects()
    {
        var window = BuildWindow(99.8m, 99.95m, 100m, 99.5m, 2000);
        var current = Snap(99.95m, 30m, 100m, 100.5m);
        var result = Trigger.TryDetect(window, current);
        Assert.False(result.Triggered);
        Assert.Contains("RSI(7)", result.Reason);
    }

    [Fact]
    public void CloseAboveBbLower_Rejects()
    {
        var window = BuildWindow(99.8m, 100.2m, 100.5m, 99.5m, 2000);
        var current = Snap(100.2m, 20m, 100m, 100.5m);
        var result = Trigger.TryDetect(window, current);
        Assert.False(result.Triggered);
        Assert.Contains("BB lower", result.Reason);
    }

    [Fact]
    public void BearishCandle_Rejects()
    {
        var window = BuildWindow(100.5m, 99.9m, 100.8m, 99.5m, 2000);
        var current = Snap(99.9m, 20m, 100m, 100.5m);
        var result = Trigger.TryDetect(window, current);
        Assert.False(result.Triggered);
        Assert.Contains("Not bullish", result.Reason);
    }

    [Fact]
    public void CloseInLowerRange_Rejects()
    {
        var window = BuildWindow(99.2m, 99.5m, 101m, 99m, 2000);
        var current = Snap(99.5m, 20m, 100m, 100.5m);
        var result = Trigger.TryDetect(window, current);
        Assert.False(result.Triggered);
        Assert.Contains("top 30%", result.Reason);
    }

    [Fact]
    public void LowVolume_Rejects()
    {
        var window = BuildWindow(99.8m, 99.95m, 100m, 99.5m, 1200);
        var current = Snap(99.95m, 20m, 100m, 100.5m);
        var result = Trigger.TryDetect(window, current);
        Assert.False(result.Triggered);
        Assert.Contains("volume", result.Reason);
    }

    [Fact]
    public void CloseAboveVwap_Rejects()
    {
        var window = BuildWindow(99.8m, 99.95m, 100m, 99.5m, 2000);
        var current = Snap(99.95m, 20m, 100m, 99m);
        var result = Trigger.TryDetect(window, current);
        Assert.False(result.Triggered);
        Assert.Contains("VWAP", result.Reason);
    }

    [Fact]
    public void InsufficientWindow_Rejects()
    {
        var window = new List<Candle> { Bar(100m, 100m, 101m, 99m, 1000, 0) };
        var current = Snap(100m, 20m, 100m, 100m);
        var result = Trigger.TryDetect(window, current);
        Assert.False(result.Triggered);
        Assert.Contains("Insufficient", result.Reason);
    }
}
