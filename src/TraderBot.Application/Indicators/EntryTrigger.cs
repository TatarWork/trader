using Microsoft.Extensions.Options;
using TraderBot.Domain.Configuration;
using TraderBot.Domain.Models;

namespace TraderBot.Application.Indicators;

/// <summary>
/// Mean reversion reversal pattern (экран 3, Min5).
///
/// Бар N-1: RSI(2) &lt; RsiOversoldThreshold — перепроданность (2 бара падения).
/// Бар N:   бычья свеча (close > open) + close в верхних 30% диапазона — разворот.
///          Volume > multiplier × avg — институциональные покупатели.
///          Close ≤ VWAP — цена не выше справедливой.
/// Вход — на баре N+1 по Open (выполняется в Backtester).
///
/// Логика устраняет «падающий нож»: вход только после подтверждения разворота.
/// </summary>
public sealed class EntryTrigger : IEntryTrigger
{
    private readonly IndicatorSettings _cfg;
    public EntryTrigger(IOptions<IndicatorSettings> opts) => _cfg = opts.Value;

    public EntryResult TryDetect(
        IReadOnlyList<Candle> window,
        IndicatorSnapshot reversalBar,
        IndicatorSnapshot oversoldBar)
    {
        var minNeeded = _cfg.VolumeAvgPeriod + 1;
        if (window.Count < minNeeded)
            return new(false, 0, $"Insufficient window: {window.Count} < {minNeeded}");

        if (!oversoldBar.RsiFast.HasValue || !reversalBar.Vwap.HasValue)
            return new(false, 0, "Indicators not ready (RSI fast, VWAP)");

        // 1. Предыдущий бар — перепродан (RSI(2) < 10)
        if (oversoldBar.RsiFast.Value >= _cfg.RsiOversoldThreshold)
            return new(false, 0, $"Previous RSI(2) {oversoldBar.RsiFast:F1} >= {_cfg.RsiOversoldThreshold:F0}");

        var bar = window[^1];

        // 2. Текущий бар — бычий (close > open)
        if (bar.Close <= bar.Open)
            return new(false, 0, $"Not bullish: close {bar.Close:F2} <= open {bar.Open:F2}");

        // 3. Close в верхних 30% диапазона бара
        var range = bar.High - bar.Low;
        if (range > 0 && (bar.High - bar.Close) / range > 0.3m)
            return new(false, 0, "Close not in top 30% of bar");

        // 4. Объём выше среднего × multiplier
        var previous = window.Take(window.Count - 1).ToList();
        var avgVolume = previous.TakeLast(_cfg.VolumeAvgPeriod).Average(c => (decimal)c.Volume);
        var requiredVolume = avgVolume * _cfg.VolumeMultiplier;
        if (bar.Volume < requiredVolume)
            return new(false, 0, $"Low volume: {bar.Volume} < {requiredVolume:F0} (avg {avgVolume:F0} × {_cfg.VolumeMultiplier:F1})");

        // 5. Close ≤ VWAP
        if (bar.Close > reversalBar.Vwap.Value)
            return new(false, 0, $"Close {bar.Close:F2} > VWAP {reversalBar.Vwap:F2}");

        return new(true, bar.Close, null);
    }
}
