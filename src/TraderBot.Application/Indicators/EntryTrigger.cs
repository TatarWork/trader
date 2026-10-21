using Microsoft.Extensions.Options;
using TraderBot.Domain.Configuration;
using TraderBot.Domain.Models;

namespace TraderBot.Application.Indicators
{
    /// <summary>
    /// Экран 3: пробой локального максимума + объём выше среднего.
    /// </summary>
    public sealed class EntryTrigger : IEntryTrigger
    {
        private readonly IndicatorSettings _cfg;
        public EntryTrigger(IOptions<IndicatorSettings> opts) => _cfg = opts.Value;

        public EntryResult TryDetect(string ticker, IReadOnlyList<Candle> window)
        {
            var minNeeded = Math.Max(_cfg.BreakoutLookback, _cfg.VolumeAvgPeriod) + 1;
            if (window.Count < minNeeded)
                return new(false, 0, $"Insufficient window: {window.Count} < {minNeeded}");

            var current = window[^1];
            var previous = window.Take(window.Count - 1).ToList();

            var localHigh = previous.TakeLast(_cfg.BreakoutLookback).Max(c => c.High);
            if (current.Close <= localHigh)
                return new(false, 0, $"No breakout: close {current.Close:F2} ≤ high {localHigh:F2}");

            var avgVolume = previous.TakeLast(_cfg.VolumeAvgPeriod).Average(c => (decimal)c.Volume);
            if (current.Volume <= avgVolume)
                return new(false, 0, $"Low volume: {current.Volume} ≤ avg {avgVolume:F0}");

            return new(true, current.Close, null);
        }
    }
}
