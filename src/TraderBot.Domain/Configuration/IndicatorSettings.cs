using System.ComponentModel.DataAnnotations;

namespace TraderBot.Domain.Configuration
{
    /// <summary>
    /// Настройки индикаторов радара. Привязка: appsettings.Scanner.
    /// </summary>
    public sealed record IndicatorSettings
    {
        public const string SectionName = "Scanner";

        [Range(2, 100)] public int RsiPeriod { get; init; } = 14;
        [Range(2, 100)] public int MacdFast { get; init; } = 12;
        [Range(2, 200)] public int MacdSlow { get; init; } = 26;
        [Range(2, 100)] public int MacdSignal { get; init; } = 9;
        [Range(2, 500)] public int EmaFastPeriod { get; init; } = 50;
        [Range(2, 500)] public int EmaSlowPeriod { get; init; } = 200;
        [Range(2, 200)] public int VolumeAvgPeriod { get; init; } = 20;
        [Range(2, 200)] public int BreakoutLookback { get; init; } = 20;

        [Range(0, 100)] public decimal RsiLongMin { get; init; } = 30m;
        [Range(0, 100)] public decimal RsiLongMax { get; init; } = 50m;
    }
}
