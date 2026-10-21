using TraderBot.Domain.Enums;

namespace TraderBot.Domain.Models
{
    public sealed record RsiPoint(
        DateTime Time,
        decimal ClosePrice,
        decimal Rsi,
        RsiZone Zone);
}
