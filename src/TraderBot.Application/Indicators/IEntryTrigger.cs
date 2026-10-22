using TraderBot.Domain.Models;

namespace TraderBot.Application.Indicators;

public sealed record EntryResult(bool Triggered, decimal EntryPrice, string? Reason);

public interface IEntryTrigger
{
    /// <summary>
    /// Проверка mean-reversion LONG-триггера на Min5.
    /// window: последние N баров (включая текущий), current: снапшот текущего бара.
    /// </summary>
    EntryResult TryDetect(IReadOnlyList<Candle> window, IndicatorSnapshot current);
}
