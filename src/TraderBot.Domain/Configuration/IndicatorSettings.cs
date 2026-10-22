using System.ComponentModel.DataAnnotations;
using TraderBot.Domain.Enums;

namespace TraderBot.Domain.Configuration;

/// <summary>
/// Настройки индикаторов и порогов стратегии. Привязка: appsettings.Scanner.
/// Валидируются на старте через ValidateOnStart — неверное значение упадёт в лог.
/// </summary>
public sealed record IndicatorSettings
{
    public const string SectionName = "Scanner";

    // ── RSI: два периода (slow на Min30, fast на Min5) ──
    [Range(2, 100)] public int RsiPeriod { get; init; } = 14;
    [Range(2, 50)] public int RsiFastPeriod { get; init; } = 2;
    [Range(0, 100)] public decimal RsiOversoldThreshold { get; init; } = 10m;
    [Range(0, 100)] public decimal RsiOverboughtThreshold { get; init; } = 75m;

    /// <summary>SetupZone (Min30): RSI(14) должен быть НИЖЕ этого порога (нет перекупленности).</summary>
    [Range(0, 100)] public decimal RsiLongMax { get; init; } = 60m;

    /// <summary>Deprecated — оставлено для обратной совместимости.</summary>
    [Range(0, 100)] public decimal RsiLongMin { get; init; } = 30m;

    // ── MACD (не используется в текущей стратегии, оставлен для расширений) ──
    [Range(2, 100)] public int MacdFast { get; init; } = 12;
    [Range(2, 200)] public int MacdSlow { get; init; } = 26;
    [Range(2, 100)] public int MacdSignal { get; init; } = 9;

    // ── EMA (тренд-фильтр Hour2) ──
    [Range(2, 200)] public int EmaFastPeriod { get; init; } = 13;
    [Range(2, 500)] public int EmaSlowPeriod { get; init; } = 50;

    // ── Bollinger Bands (для future-экспериментов; в EntryTrigger не используется) ──
    [Range(2, 200)] public int BbPeriod { get; init; } = 20;
    [Range(0.5, 5.0)] public decimal BbStdDevMultiplier { get; init; } = 2.0m;

    // ── ATR (динамический стоп) ──
    [Range(2, 200)] public int AtrPeriod { get; init; } = 14;
    [Range(0.0005, 0.01)] public decimal MinAtrPercent { get; init; } = 0.002m;

    // ── Volume (подтверждение reversal) ──
    [Range(2, 200)] public int VolumeAvgPeriod { get; init; } = 20;
    [Range(1.0, 5.0)] public decimal VolumeMultiplier { get; init; } = 1.5m;

    /// <summary>Deprecated — оставлено для обратной совместимости.</summary>
    [Range(2, 200)] public int BreakoutLookback { get; init; } = 20;

    // ── Таймфреймы трёх экранов ──
    public TimeFrame TrendTimeframe { get; init; } = TimeFrame.Hour2;
    public TimeFrame SetupTimeframe { get; init; } = TimeFrame.Min30;
    public TimeFrame EntryTimeframe { get; init; } = TimeFrame.Min5;
}