using Microsoft.Extensions.Options;
using TraderBot.Domain.Configuration;
using TraderBot.Domain.Models;

namespace TraderBot.Application.Indicators
{
    /// <summary>
    /// Экран 3: пробой локального максимума + объём выше среднего.
    ///
    /// Условия входа (все должны выполниться):
    /// 1. Close текущего бара > max(High) за BreakoutLookback предыдущих баров — пробой.
    /// 2. Volume текущего бара > avg(Volume) за VolumeAvgPeriod предыдущих баров — подтверждение.
    /// 3. Close > Open — бычья свеча (покупатели доминируют).
    /// 4. Close в верхних 30% диапазона бара — покупатели удержали цену у максимума
    ///    (не «пробой на тени», когда цена откатилась к середине).
    ///
    /// Пункты 3–4 отсеивают «ложные пробои», когда цена колет уровень и сразу откатывается.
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

            // 1. Пробой локального максимума
            var localHigh = previous.TakeLast(_cfg.BreakoutLookback).Max(c => c.High);
            if (current.Close <= localHigh)
                return new(false, 0, $"No breakout: close {current.Close:F2} ≤ high {localHigh:F2}");

            // 2. Объём выше среднего
            var avgVolume = previous.TakeLast(_cfg.VolumeAvgPeriod).Average(c => (decimal)c.Volume);
            if (current.Volume <= avgVolume)
                return new(false, 0, $"Low volume: {current.Volume} ≤ avg {avgVolume:F0}");

            // 3. Бычья свеча: close > open
            if (current.Close <= current.Open)
                return new(false, 0,
                    $"Not a bullish candle: close {current.Close:F2} ≤ open {current.Open:F2}");

            // 4. Close в верхних 30% диапазона бара
            var range = current.High - current.Low;
            if (range > 0)
            {
                var upperFractionFromHigh = (current.High - current.Close) / range;   // 0 = закрытие на high
                if (upperFractionFromHigh > 0.3m)
                    return new(false, 0,
                        $"Close in lower 70% of range: close {current.Close:F2}, high {current.High:F2}, low {current.Low:F2}");
            }

            return new(true, current.Close, null);
        }
    }
}
