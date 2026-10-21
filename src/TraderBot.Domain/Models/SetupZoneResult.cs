using TraderBot.Domain.Enums;

namespace TraderBot.Domain.Models
{
    public sealed record SetupZoneResult(bool InZone, TradePhase Phase, string? Reason);
}
