using TraderBot.Domain.Models;

namespace TraderBot.Application.Indicators
{
    /// <summary>
    /// Экран 1: цена выше EMA(fast) на Hour2 → разрешение на LONG.
    /// </summary>
    public interface ITrendFilter
    {
        bool IsUptrend(IndicatorSnapshot hour2Snapshot);
    }
}
