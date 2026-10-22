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
        RsiFastPeriod = 2,
        RsiOversoldThreshold = 10m,
        VolumeAvgPeriod = 20,
        VolumeMultiplier = 1.5m
    }));

    private static Candle Bar(
        decimal open, decimal close, decimal high, decimal low, long volume, int minOffset) =>
        new(DateTime.UtcNow.AddMinutes(minOffset), open, high, low, close, volume, true);

    private static IndicatorSnapshot Snap(decimal close, decimal? rsiFast, decimal? vwap) =>
        new(DateTime.UtcNow, close, RsiFast: rsiFast, Vwap: vwap);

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
        var oversold = Snap(99.5m, 5m, 99.5m);   // bar N-1: RSI<10
        var reversal = Snap(99.95m, 15m, 100.5m); // bar N: RSI recovered, close < VWAP

        var result = Trigger.TryDetect(window, reversal, oversold);
        Assert.True(result.Triggered, result.Reason);
        Assert.Equal(99.95m, result.EntryPrice);
    }

    [Fact]
    public void PreviousBarNotOversold_Rejects()
    {
        var window = BuildWindow(99.8m, 99.95m, 100m, 99.5m, 2000);
        var oversold = Snap(99.5m, 15m, 99.5m);   // RSI=15 >= 10 → не oversold
        var reversal = Snap(99.95m, 15m, 100.5m);

        var result = Trigger.TryDetect(window, reversal, oversold);
        Assert.False(result.Triggered);
        Assert.Contains("RSI", result.Reason);
    }

    [Fact]
    public void BearishReversalBar_Rejects()
    {
        var window = BuildWindow(100.5m, 99.9m, 100.8m, 99.5m, 2000);  // медвежья
        var oversold = Snap(99.5m, 5m, 99.5m);
        var reversal = Snap(99.9m, 10m, 100.5m);

        var result = Trigger.TryDetect(window, reversal, oversold);
        Assert.False(result.Triggered);
        Assert.Contains("Not bullish", result.Reason);
    }

    [Fact]
    public void CloseInLowerRange_Rejects()
    {
        // Бычья, но close далеко от high: H=101, L=99, C=99.5 → 75% от high
        var window = BuildWindow(99.2m, 99.5m, 101m, 99m, 2000);
        var oversold = Snap(99m, 5m, 99m);
        var reversal = Snap(99.5m, 12m, 100.5m);

        var result = Trigger.TryDetect(window, reversal, oversold);
        Assert.False(result.Triggered);
        Assert.Contains("top 30%", result.Reason);
    }

    [Fact]
    public void LowVolume_Rejects()
    {
        var window = BuildWindow(99.8m, 99.95m, 100m, 99.5m, 1200);   // 1200 < 1500
        var oversold = Snap(99.5m, 5m, 99.5m);
        var reversal = Snap(99.95m, 15m, 100.5m);

        var result = Trigger.TryDetect(window, reversal, oversold);
        Assert.False(result.Triggered);
        Assert.Contains("volume", result.Reason);
    }

    [Fact]
    public void CloseAboveVwap_Rejects()
    {
        var window = BuildWindow(99.8m, 99.95m, 100m, 99.5m, 2000);
        var oversold = Snap(99.5m, 5m, 99.5m);
        var reversal = Snap(99.95m, 15m, 99m);   // VWAP 99 < close 99.95

        var result = Trigger.TryDetect(window, reversal, oversold);
        Assert.False(result.Triggered);
        Assert.Contains("VWAP", result.Reason);
    }

    [Fact]
    public void InsufficientWindow_Rejects()
    {
        var window = new List<Candle> { Bar(100m, 100m, 101m, 99m, 1000, 0) };
        var oversold = Snap(99.5m, 5m, 99.5m);
        var reversal = Snap(100m, 15m, 100m);

        var result = Trigger.TryDetect(window, reversal, oversold);
        Assert.False(result.Triggered);
        Assert.Contains("Insufficient", result.Reason);
    }
}