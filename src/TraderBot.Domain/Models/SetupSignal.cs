using TraderBot.Domain.Enums;

namespace TraderBot.Domain.Models
{
    public sealed record SetupSignal(
        DateTime Time,
        string Ticker,
        TradePhase Phase,
        TradeDirection Direction,
        decimal EntryPrice,
        IndicatorSnapshot Snapshot,
        bool IsValid,
        string? RejectionReason);
}
