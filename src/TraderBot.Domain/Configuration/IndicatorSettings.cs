using System.ComponentModel.DataAnnotations;
using TraderBot.Domain.Enums;

namespace TraderBot.Domain.Configuration;

public sealed record IndicatorSettings
{
    public const string SectionName = "Scanner";

    // RSI: slow (Min30) + fast (Min5)
    [Range(2, 100)] public int RsiPeriod { get; init; } = 14;
    [Range(2, 50)] public int RsiFastPeriod { get; init; } = 7;
    [Range(0, 100)] public decimal RsiOversoldThreshold { get; init; } = 25m;
    [Range(0, 100)] public decimal RsiOverboughtThreshold { get; init; } = 75m;
    [Range(0, 100)] public decimal RsiLongMax { get; init; } = 60m;
    [Range(0, 100)] public decimal RsiLongMin { get; init; } = 30m;  // deprecated

    // MACD (не используется в v1, для совместимости)
    [Range(2, 100)] public int MacdFast { get; init; } = 12;
    [Range(2, 200)] public int MacdSlow { get; init; } = 26;
    [Range(2, 100)] public int MacdSignal { get; init; } = 9;

    // EMA (тренд-фильтр Hour2)
    [Range(2, 200)] public int EmaFastPeriod { get; init; } = 13;
    [Range(2, 500)] public int EmaSlowPeriod { get; init; } = 50;

    // Bollinger
    [Range(2, 200)] public int BbPeriod { get; init; } = 20;
    [Range(0.5, 5.0)] public decimal BbStdDevMultiplier { get; init; } = 2.0m;

    // ATR (дин. стоп)
    [Range(2, 200)] public int AtrPeriod { get; init; } = 14;
    [Range(0.0005, 0.01)] public decimal MinAtrPercent { get; init; } = 0.002m;

    // Volume
    [Range(2, 200)] public int VolumeAvgPeriod { get; init; } = 20;
    [Range(1.0, 5.0)] public decimal VolumeMultiplier { get; init; } = 1.5m;

    // Deprecated
    [Range(2, 200)] public int BreakoutLookback { get; init; } = 20;

    // Таймфреймы
    public TimeFrame TrendTimeframe { get; init; } = TimeFrame.Hour2;
    public TimeFrame SetupTimeframe { get; init; } = TimeFrame.Min30;
    public TimeFrame EntryTimeframe { get; init; } = TimeFrame.Min5;
}
