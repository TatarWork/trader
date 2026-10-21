using TraderBot.Domain.Enums;

namespace TraderBot.Application.Backtesting
{
    public sealed record BacktestTrade(
        DateTime SignalTime,
        DateTime EntryTime,
        DateTime ExitTime,
        decimal EntryPrice,
        decimal ExitPrice,
        int Quantity,
        TradeDirection Direction,
        TradePhase Phase,
        TradeOutcome Outcome,
        decimal Pnl,
        decimal PnlPercent);
}
