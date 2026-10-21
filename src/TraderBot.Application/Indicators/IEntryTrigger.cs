using TraderBot.Domain.Models;

namespace TraderBot.Application.Indicators
{
    /// <summary>
    /// Экран 3: пробой локального максимума + объём выше среднего.
    /// </summary>
    public interface IEntryTrigger
    {
        /// <summary>
        /// Проверяет окно Min5-свечей (последняя = текущая). Всего нужно max(BreakoutLookback, VolumeAvgPeriod)+1.
        /// </summary>
        EntryResult TryDetect(string ticker, IReadOnlyList<Candle> window);
    }
}
