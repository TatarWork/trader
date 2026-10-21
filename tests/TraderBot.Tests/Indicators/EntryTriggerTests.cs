using Microsoft.Extensions.Options;
using TraderBot.Application.Indicators;
using TraderBot.Domain.Configuration;
using TraderBot.Domain.Models;

namespace TraderBot.Tests;

public class EntryTriggerTests
{
    private static readonly IEntryTrigger Trigger = new EntryTrigger(Options.Create(new IndicatorSettings
    {
        BreakoutLookback = 5,
        VolumeAvgPeriod = 5
    }));

    private static Candle Bar(decimal close, decimal high, long volume, int minOffset) =>
        new(DateTime.UtcNow.AddMinutes(minOffset), close, high, close - 1m, close, volume, true);

    [Fact]
    public void BreakoutWithVolume_Triggers()
    {
        var window = new List<Candle>();
        for (int i = 0; i < 5; i++)
            window.Add(Bar(close: 100m, high: 101m, volume: 1000, minOffset: i * 5));
        window.Add(Bar(close: 102m, high: 102.5m, volume: 5000, minOffset: 30));  // breakout + high volume

        var result = Trigger.TryDetect("TEST", window);
        Assert.True(result.Triggered, result.Reason);
    }

    [Fact]
    public void NoBreakout_Rejects()
    {
        var window = new List<Candle>();
        for (int i = 0; i < 5; i++)
            window.Add(Bar(close: 100m, high: 101m, volume: 1000, minOffset: i * 5));
        window.Add(Bar(close: 100.5m, high: 100.6m, volume: 5000, minOffset: 30));  // не пробил 101

        var result = Trigger.TryDetect("TEST", window);
        Assert.False(result.Triggered);
        Assert.Contains("No breakout", result.Reason);
    }

    [Fact]
    public void LowVolume_Rejects()
    {
        var window = new List<Candle>();
        for (int i = 0; i < 5; i++)
            window.Add(Bar(close: 100m, high: 101m, volume: 1000, minOffset: i * 5));
        window.Add(Bar(close: 102m, high: 102.5m, volume: 500, minOffset: 30));  // низкий объём

        var result = Trigger.TryDetect("TEST", window);
        Assert.False(result.Triggered);
        Assert.Contains("volume", result.Reason);
    }

    [Fact]
    public void InsufficientWindow_Rejects()
    {
        var window = new List<Candle> { Bar(100m, 101m, 1000, 0) };
        var result = Trigger.TryDetect("TEST", window);
        Assert.False(result.Triggered);
        Assert.Contains("Insufficient", result.Reason);
    }
}
