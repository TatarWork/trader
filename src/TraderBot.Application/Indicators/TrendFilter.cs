using TraderBot.Domain.Models;

namespace TraderBot.Application.Indicators
{
    /// <summary>
    /// Экран 1: цена выше EMA(fast) на Hour2 → разрешение на LONG.
    /// </summary>
    public sealed class TrendFilter : ITrendFilter
    {
        public bool IsUptrend(IndicatorSnapshot snapshot)
        {
            return snapshot.EmaFast.HasValue && snapshot.Close > snapshot.EmaFast.Value;
        }
    }
}
