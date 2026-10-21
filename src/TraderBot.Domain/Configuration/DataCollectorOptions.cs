using System.ComponentModel.DataAnnotations;

namespace TraderBot.Domain.Configuration
{
    /// <summary>
    /// Настройки сборщика свечей. Привязка: appsettings.DataCollector.
    /// </summary>
    public sealed record DataCollectorOptions
    {
        public const string SectionName = "DataCollector";

        [Required, MinLength(1, ErrorMessage = "DataCollector:Tickers must contain at least one ticker")]
        public string[] Tickers { get; init; } = Array.Empty<string>();

        /// <summary>
        /// Интервал опроса в минутах (после backfill).
        /// </summary>
        [Range(1, 120)] public int PollIntervalMinutes { get; init; } = 15;

        /// <summary>
        /// Сколько дней грузить при самом первом старте (когда для тикера нет ни одной свечи).
        /// </summary>
        [Range(1, 365)] public int BackfillDays { get; init; } = 30;

        /// <summary>
        /// Сколько последних свечей запрашивать при инкрементальном обновлении.
        /// </summary>
        [Range(1, 500)] public int IncrementalLookback { get; init; } = 50;
    }
}
