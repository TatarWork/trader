using TraderBot.Domain.Models;

namespace TraderBot.Application.Indicators;

public sealed record EntryResult(bool Triggered, decimal EntryPrice, string? Reason);

public interface IEntryTrigger
{
    /// <summary>
    /// Проверка reversal-паттерна:
    /// - oversoldBar (бар N-1): RSI(2) &lt; threshold → перепродано
    /// - reversalBar (бар N): бычья свеча, close в top 30%, объём, VWAP
    /// Вход выполняется Backtester'ом на баре N+1 (следующим Open).
    /// </summary>
    EntryResult TryDetect(
        IReadOnlyList<Candle> window,
        IndicatorSnapshot reversalBar,
        IndicatorSnapshot oversoldBar);
}
