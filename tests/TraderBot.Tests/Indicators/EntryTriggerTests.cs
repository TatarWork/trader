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

    // ───────── helpers ─────────
    // Бар с настраиваемыми OHLC — для проверки «бычьей свечи» и позиции close в диапазоне
    private static Candle Bar(decimal open, decimal close, decimal high, decimal low, long volume, int minOffset) =>
        new(DateTime.UtcNow.AddMinutes(minOffset), open, high, low, close, volume, true);

    private static Candle BullBar(decimal close, decimal high, long volume, int minOffset) =>
        Bar(open: close - 0.5m, close: close, high: high, low: close - 1m, volume: volume, minOffset: minOffset);

    // ───────── базовые тесты (совместимы со старым EntryTrigger) ─────────

    [Fact]
    public void BreakoutWithVolumeAndBullBar_Triggers()
    {
        // 5 предыдущих баров с high=101, объёмом 1000.
        // Текущий бар: open=101.5, close=102.3, high=102.5, low=101, объём=5000.
        // Range=1.5, (high-close)/range=(102.5-102.3)/1.5=0.133 → 13.3% < 30% ✓ (close у high)
        var window = new List<Candle>();
        for (int i = 0; i < 5; i++)
            window.Add(BullBar(close: 100m, high: 101m, volume: 1000, minOffset: i * 5));
        window.Add(Bar(open: 101.5m, close: 102.3m, high: 102.5m, low: 101m, volume: 5000, minOffset: 30));

        var result = Trigger.TryDetect("TEST", window);
        Assert.True(result.Triggered, result.Reason);
        Assert.Equal(102.3m, result.EntryPrice);
    }

    [Fact]
    public void NoBreakout_Rejects()
    {
        // close=100.5 < high=101 → пробоя нет
        var window = new List<Candle>();
        for (int i = 0; i < 5; i++)
            window.Add(BullBar(close: 100m, high: 101m, volume: 1000, minOffset: i * 5));
        window.Add(Bar(open: 100m, close: 100.5m, high: 100.6m, low: 99.5m, volume: 5000, minOffset: 30));

        var result = Trigger.TryDetect("TEST", window);
        Assert.False(result.Triggered);
        Assert.Contains("No breakout", result.Reason);
    }

    [Fact]
    public void LowVolume_Rejects()
    {
        // Пробой есть, но объём=500 < среднего 1000 → не подтверждён
        var window = new List<Candle>();
        for (int i = 0; i < 5; i++)
            window.Add(BullBar(close: 100m, high: 101m, volume: 1000, minOffset: i * 5));
        window.Add(Bar(open: 101.5m, close: 102m, high: 102.5m, low: 101m, volume: 500, minOffset: 30));

        var result = Trigger.TryDetect("TEST", window);
        Assert.False(result.Triggered);
        Assert.Contains("volume", result.Reason);
    }

    [Fact]
    public void InsufficientWindow_Rejects()
    {
        // Один бар — недостаточно для проверки пробоя и объёма (нужно max(5,5)+1=6)
        var window = new List<Candle> { BullBar(100m, 101m, 1000, 0) };
        var result = Trigger.TryDetect("TEST", window);
        Assert.False(result.Triggered);
        Assert.Contains("Insufficient", result.Reason);
    }

    // ───────── новые тесты (Эксперимент 4) ─────────

    [Fact]
    public void BearishCandle_Rejects()
    {
        // Пробой + объём есть, но свеча медвежья: close=102 < open=102.5
        // Это «пробой на откате» — цена колола уровень и ушла вниз.
        var window = new List<Candle>();
        for (int i = 0; i < 5; i++)
            window.Add(BullBar(close: 100m, high: 101m, volume: 1000, minOffset: i * 5));
        window.Add(Bar(open: 102.5m, close: 102m, high: 103m, low: 101.5m, volume: 5000, minOffset: 30));

        var result = Trigger.TryDetect("TEST", window);
        Assert.False(result.Triggered);
        Assert.Contains("bullish", result.Reason);
    }

    [Fact]
    public void CloseInLowerRange_Rejects()
    {
        // Пробой + объём + бычья свеча (close > open), но close в нижней части диапазона:
        // open=100.5, close=101.5, high=103, low=100.5 → close на (103-101.5)/(103-100.5)=0.6 → 60% от high
        // 60% > 30% → отклонён: покупатели не удержали цену у максимума.
        var window = new List<Candle>();
        for (int i = 0; i < 5; i++)
            window.Add(BullBar(close: 100m, high: 101m, volume: 1000, minOffset: i * 5));
        window.Add(Bar(open: 100.5m, close: 101.5m, high: 103m, low: 100.5m, volume: 5000, minOffset: 30));

        var result = Trigger.TryDetect("TEST", window);
        Assert.False(result.Triggered);
        Assert.Contains("lower 70%", result.Reason);
    }

    [Fact]
    public void DojiAtHigh_Rejects()
    {
        // Бычья (слегка) свеча, close в верхних 30% — но open=close (дожи).
        // Для строгости требуем close > open, а не >=.
        var window = new List<Candle>();
        for (int i = 0; i < 5; i++)
            window.Add(BullBar(close: 100m, high: 101m, volume: 1000, minOffset: i * 5));
        window.Add(Bar(open: 102m, close: 102m, high: 102.5m, low: 101.5m, volume: 5000, minOffset: 30));

        var result = Trigger.TryDetect("TEST", window);
        Assert.False(result.Triggered);
        Assert.Contains("bullish", result.Reason);
    }
}
