using TraderBot.Domain.Configuration;
using TraderBot.Domain.Models;

namespace TraderBot.Application.Indicators
{
    public interface IIndicatorCalculator
    {
        decimal?[] CalculateEma(IReadOnlyList<decimal> values, int period);

        decimal?[] CalculateRsi(IReadOnlyList<decimal> closes, int period);

        (decimal?[] Macd, decimal?[] Signal, decimal?[] Histogram) CalculateMacd(
            IReadOnlyList<decimal> closes, int fastPeriod, int slowPeriod, int signalPeriod);

        IReadOnlyList<IndicatorSnapshot> BuildSnapshots(IReadOnlyList<Candle> candles, IndicatorSettings settings);
    }
}
