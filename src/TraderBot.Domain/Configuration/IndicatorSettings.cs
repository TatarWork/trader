using System.ComponentModel.DataAnnotations;
using TraderBot.Domain.Enums;

namespace TraderBot.Domain.Configuration
{
    /// <summary>
    /// Настройки индикаторов радара. Привязка: appsettings.Scanner.
    /// </summary>
    public sealed record IndicatorSettings
    {
        public const string SectionName = "Scanner";

        // ── Периоды индикаторов (IndicatorCalculator) ──
        [Range(2, 100)] public int RsiPeriod { get; init; } = 14;
        [Range(2, 100)] public int MacdFast { get; init; } = 12;
        [Range(2, 200)] public int MacdSlow { get; init; } = 26;
        [Range(2, 100)] public int MacdSignal { get; init; } = 9;

        // EMA: 13 — Elder Impulse System (быстрая), 50 — задел на будущее
        [Range(2, 200)] public int EmaFastPeriod { get; init; } = 13;
        [Range(2, 500)] public int EmaSlowPeriod { get; init; } = 50;

        // ── Пороги сетапа (детекторы) ──
        [Range(0, 100)] public decimal RsiLongMin { get; init; } = 30m;
        [Range(0, 100)] public decimal RsiLongMax { get; init; } = 50m;
        [Range(2, 200)] public int BreakoutLookback { get; init; } = 20;
        [Range(2, 200)] public int VolumeAvgPeriod { get; init; } = 20;

        // ── Таймфреймы трёх экранов ──
        public TimeFrame TrendTimeframe { get; init; } = TimeFrame.Hour2;
        public TimeFrame SetupTimeframe { get; init; } = TimeFrame.Min30;
        public TimeFrame EntryTimeframe { get; init; } = TimeFrame.Min5;
    }
}
