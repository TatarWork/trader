namespace TraderBot.Application.Backtesting
{
    public sealed record BacktestResult(
        string Ticker,
        DateTime From,
        DateTime To,
        decimal InitialDeposit,
        decimal FinalDeposit,
        int TotalTrades,
        int WinningTrades,
        int LosingTrades,
        decimal WinRate,
        decimal GrossProfit,
        decimal GrossLoss,
        decimal ProfitFactor,
        decimal NetPnl,
        decimal NetPnlPercent,
        decimal MaxDrawdownPercent,
        decimal AvgWin,
        decimal AvgLoss,
        IReadOnlyList<BacktestTrade> Trades);
}
