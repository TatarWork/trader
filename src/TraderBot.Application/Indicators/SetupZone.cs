using Microsoft.Extensions.Options;
using TraderBot.Domain.Configuration;
using TraderBot.Domain.Enums;
using TraderBot.Domain.Models;

namespace TraderBot.Application.Indicators
{
    /// <summary>
    /// Экран 2: RSI в зоне 30–50 + MACD-гистограмма растёт.
    /// Возвращает фазу (Impulse / Correction / Continuation) для выбора размера тейка.
    /// </summary>
    public sealed class SetupZone : ISetupZone
    {
        private readonly IndicatorSettings _indicatorConfig;

        public SetupZone(IOptions<IndicatorSettings> opts) => _indicatorConfig = opts.Value;

        public SetupZoneResult Evaluate(IndicatorSnapshot current, IndicatorSnapshot previous)
        {
            if (!current.Rsi.HasValue || !current.MacdHistogram.HasValue || !previous.MacdHistogram.HasValue)
                return new(false, TradePhase.Continuation, "Indicators not ready");

            if (current.Rsi.Value < _indicatorConfig.RsiLongMin || current.Rsi.Value > _indicatorConfig.RsiLongMax)
                return new(false, TradePhase.Continuation,
                    $"RSI {current.Rsi:F1} out of {_indicatorConfig.RsiLongMin:F0}–{_indicatorConfig.RsiLongMax:F0}");

            if (current.MacdHistogram.Value <= previous.MacdHistogram.Value)
                return new(false, TradePhase.Continuation,
                    $"MACD histogram not rising ({previous.MacdHistogram:F3} → {current.MacdHistogram:F3})");

            var phase = DeterminePhase(current, previous);
            return new(true, phase, null);
        }

        private static TradePhase DeterminePhase(IndicatorSnapshot current, IndicatorSnapshot previous)
        {
            // Пересечение гистограммы через ноль снизу вверх → сильная коррекция
            if (previous.MacdHistogram!.Value < 0 && current.MacdHistogram!.Value >= 0)
                return TradePhase.Correction;

            if (current.Rsi!.Value >= 55)
                return TradePhase.Impulse;

            return TradePhase.Continuation;
        }
    }
}
