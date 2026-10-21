using System.ComponentModel.DataAnnotations;
using TraderBot.Domain.Enums;

namespace TraderBot.Domain.Configuration
{
    /// <summary>
    /// Настройки риск-менеджмента. Привязка: appsettings.Trading:Risk.
    /// [Range] проверяются на старте приложения (ValidateOnStart) — при некорректном
    /// значении контейнер упадёт с понятной ошибкой, а не запустится с неверными числами.
    /// </summary>
    public sealed record RiskOptions
    {
        public const string SectionName = "Trading:Risk";

        [Range(0.0001, 0.005, ErrorMessage = "CommissionPerSide must be between 0.0001 and 0.005")]
        public decimal CommissionPerSide { get; init; } = 0.0005m;

        [Range(0.001, 0.01, ErrorMessage = "StopPercent must be between 0.001 and 0.01 (0.1%–1%)")]
        public decimal StopPercent { get; init; } = 0.0035m;

        [Range(0.001, 0.05, ErrorMessage = "TakeImpulse must be between 0.001 and 0.05")]
        public decimal TakeImpulse { get; init; } = 0.010m;

        [Range(0.001, 0.05, ErrorMessage = "TakeCorrection must be between 0.001 and 0.05")]
        public decimal TakeCorrection { get; init; } = 0.008m;

        [Range(0.001, 0.05, ErrorMessage = "TakeContinuation must be between 0.001 and 0.05")]
        public decimal TakeContinuation { get; init; } = 0.008m;

        [Range(1.0, 4.0, ErrorMessage = "MaxLeverage must be between 1.0 and 4.0 (broker limit)")]
        public decimal MaxLeverage { get; init; } = 2.2m;

        [Range(0.001, 0.05, ErrorMessage = "MaxRiskPerTrade must be between 0.001 and 0.05")]
        public decimal MaxRiskPerTrade { get; init; } = 0.01m;

        [Range(0.001, 0.10, ErrorMessage = "DailyLossLimit must be between 0.001 and 0.10")]
        public decimal DailyLossLimit { get; init; } = 0.02m;

        [Range(1, 5, ErrorMessage = "MaxConsecutiveStops must be between 1 and 5")]
        public int MaxConsecutiveStops { get; init; } = 2;

        [Range(1, 10, ErrorMessage = "MaxTradesPerDay must be between 1 and 10")]
        public int MaxTradesPerDay { get; init; } = 3;

        [Range(1, 100_000)]
        public int LotSize { get; init; } = 1;

        public decimal TakeFor(TradePhase phase) => phase switch
        {
            TradePhase.Impulse => TakeImpulse,
            TradePhase.Correction => TakeCorrection,
            TradePhase.Continuation => TakeContinuation,
            _ => throw new ArgumentOutOfRangeException(nameof(phase))
        };
    }
}
