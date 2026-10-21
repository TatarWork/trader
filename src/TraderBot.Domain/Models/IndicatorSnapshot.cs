namespace TraderBot.Domain.Models
{
    public sealed record IndicatorSnapshot(
        DateTime Time,
        decimal Close,
        decimal? Rsi,
        decimal? Macd,
        decimal? MacdSignal,
        decimal? MacdHistogram,
        decimal? EmaFast,
        decimal? EmaSlow);
}
