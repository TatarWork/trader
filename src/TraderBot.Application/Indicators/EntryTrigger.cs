using Microsoft.Extensions.Options;
using TraderBot.Domain.Configuration;
using TraderBot.Domain.Models;

namespace TraderBot.Application.Indicators;

/// <summary>
/// Mean reversion LONG-триггер (экран 3, Min5).
/// Все условия должны выполниться:
/// 1. RSI(7) &lt; RsiOversoldThreshold (25) — сильная перепроданность.
/// 2. Close &lt; BB lower — цена у/below нижней полосы (экстремум).
/// 3. Бычья разворотная свеча: Close > Open И Close в верхних 30% диапазона бара.
/// 4. Volume &gt; VolumeMultiplier × avg(VolumeAvgPeriod) — покупатели пришли на объёме.
/// 5. Close &lt;= VWAP — покупаем у/ниже справедливой цены (возврат к среднему).
/// </summary>
public sealed class EntryTrigger : IEntryTrigger
{
    private readonly IndicatorSettings _cfg;
    public EntryTrigger(IOptions<IndicatorSettings> opts) => _cfg = opts.Value;

    public EntryResult TryDetect(IReadOnlyList<Candle> window, IndicatorSnapshot current)
    {
        var minNeeded = Math.Max(_cfg.VolumeAvgPeriod, _cfg.BbPeriod) + 1;
        if (window.Count < minNeeded)
            return new(false, 0, $"Insufficient window: {window.Count} < {minNeeded}");

        if (!current.RsiFast.HasValue || !current.BbLower.HasValue || !current.Vwap.HasValue)
            return new(false, 0, "Indicators not ready (RSI(7), BB lower, VWAP)");

        var bar = window[^1];
        var previous = window.Take(window.Count - 1).ToList();

        if (current.RsiFast.Value >= _cfg.RsiOversoldThreshold)
            return new(false, 0, $"RSI(7) {current.RsiFast:F1} >= {_cfg.RsiOversoldThreshold:F0}");

        if (current.Close >= current.BbLower.Value)
            return new(false, 0, $"Close {current.Close:F2} >= BB lower {current.BbLower:F2}");

        if (bar.Close <= bar.Open)
            return new(false, 0, $"Not bullish: close {bar.Close:F2} <= open {bar.Open:F2}");
        var range = bar.High - bar.Low;
        if (range > 0 && (bar.High - bar.Close) / range > 0.3m)
            return new(false, 0, $"Close not in top 30% of bar");

        var avgVolume = previous.TakeLast(_cfg.VolumeAvgPeriod).Average(c => (decimal)c.Volume);
        var requiredVolume = avgVolume * _cfg.VolumeMultiplier;
        if (bar.Volume < requiredVolume)
            return new(false, 0, $"Low volume: {bar.Volume} < {requiredVolume:F0} (avg {avgVolume:F0} × {_cfg.VolumeMultiplier:F1})");

        if (current.Close > current.Vwap.Value)
            return new(false, 0, $"Close {current.Close:F2} > VWAP {current.Vwap:F2}");

        return new(true, bar.Close, null);
    }
}
