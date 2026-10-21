namespace TraderBot.Application.Backtesting
{
    /// <summary>
    /// Бэктестер трёхэкранной стратегии (вариант B: TrendFilter + SetupZone + EntryTrigger).
    /// </summary>
    public interface IBacktester
    {
        Task<BacktestResult> RunAsync(
            string ticker, DateTime from, DateTime to,
            BacktestOptions options, CancellationToken ct = default);
    }
}
