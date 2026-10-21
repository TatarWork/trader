namespace TraderBot.Domain.Models
{
    public sealed record Candle(
        DateTime Time,
        decimal Open,
        decimal High,
        decimal Low,
        decimal Close,
        long Volume,
        bool IsComplete);
}
