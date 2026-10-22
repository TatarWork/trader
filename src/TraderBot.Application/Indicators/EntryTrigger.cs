using Microsoft.Extensions.Options;
using TraderBot.Domain.Configuration;
using TraderBot.Domain.Models;

namespace TraderBot.Application.Indicators;

public sealed class EntryTrigger : IEntryTrigger
{
    private readonly IndicatorSettings _cfg;
    public EntryTrigger(IOptions<IndicatorSettings> opts) => _cfg = opts.Value;

    public EntryResult TryDetect(IReadOnlyList<Candle> window, IndicatorSnapshot current)
    {
        var minNeeded = _cfg.VolumeAvgPeriod + 1;
        if (window.Count < minNeeded)
            return new(false, 0, $"Insufficient window: {window.Count} < {minNeeded}");

        if (!current.RsiFast.HasValue || !current.Vwap.HasValue)
            return new(false, 0, "Indicators not ready (RSI fast, VWAP)");

        var bar = window[^1];
        var previous = window.Take(window.Count - 1).ToList();

        // 1. RSI(2) oversold
        if (current.RsiFast.Value >= _cfg.RsiOversoldThreshold)
            return new(false, 0, $"RSI fast {current.RsiFast:F1} >= {_cfg.RsiOversoldThreshold:F0}");

        // 2. Объём
        var avgVolume = previous.TakeLast(_cfg.VolumeAvgPeriod).Average(c => (decimal)c.Volume);
        var requiredVolume = avgVolume * _cfg.VolumeMultiplier;
        if (bar.Volume < requiredVolume)
            return new(false, 0, $"Low volume: {bar.Volume} < {requiredVolume:F0} (avg {avgVolume:F0} × {_cfg.VolumeMultiplier:F1})");

        // 3. Close <= VWAP
        if (current.Close > current.Vwap.Value)
            return new(false, 0, $"Close {current.Close:F2} > VWAP {current.Vwap:F2}");

        return new(true, bar.Close, null);
    }
}