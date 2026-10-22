using System.ComponentModel.DataAnnotations;
using TraderBot.Domain.Enums;

namespace TraderBot.Domain.Configuration;

public sealed record RiskOptions
{
    public const string SectionName = "Trading:Risk";

    [Range(0.0001, 0.005)] public decimal CommissionPerSide { get; init; } = 0.0005m;

    [Range(0.001, 0.05)] public decimal TakeLong { get; init; } = 0.015m;
    [Range(0.001, 0.05)] public decimal TakeShort { get; init; } = 0.008m;

    [Range(0.5, 5.0)] public decimal AtrStopMultiplier { get; init; } = 1.5m;
    [Range(0.001, 0.02)] public decimal MinStopPercent { get; init; } = 0.003m;
    [Range(1, 100)] public int MinStopTicks { get; init; } = 20;

    [Range(1.0, 4.0)] public decimal MaxLeverage { get; init; } = 2.2m;
    [Range(0.001, 0.05)] public decimal MaxRiskPerTrade { get; init; } = 0.01m;
    [Range(0.001, 0.10)] public decimal DailyLossLimit { get; init; } = 0.02m;

    [Range(1, 5)] public int MaxConsecutiveStops { get; init; } = 2;
    [Range(1, 10)] public int MaxTradesPerDay { get; init; } = 3;

    [Range(1, 100_000)] public int LotSize { get; init; } = 1;

    // Deprecated (для обратной совместимости)
    [Range(0.001, 0.01)] public decimal StopPercent { get; init; } = 0.005m;
    [Range(0.001, 0.05)] public decimal TakeImpulse { get; init; } = 0.015m;
    [Range(0.001, 0.05)] public decimal TakeCorrection { get; init; } = 0.015m;
    [Range(0.001, 0.05)] public decimal TakeContinuation { get; init; } = 0.015m;

    public decimal TakeFor(TradePhase phase) => phase switch
    {
        TradePhase.Impulse => TakeImpulse,
        TradePhase.Correction => TakeCorrection,
        TradePhase.Continuation => TakeContinuation,
        _ => throw new ArgumentOutOfRangeException(nameof(phase))
    };
}
