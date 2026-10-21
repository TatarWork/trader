using TraderBot.Domain.Configuration;
using TraderBot.Domain.Models;

namespace TraderBot.Application.Indicators
{
    public sealed class IndicatorCalculator : IIndicatorCalculator
    {
        public decimal?[] CalculateEma(IReadOnlyList<decimal> values, int period)
        {
            var result = new decimal?[values.Count];
            if (values.Count < period) return result;

            var multiplier = 2m / (period + 1);
            var sum = 0m;
            for (int i = 0; i < period; i++) sum += values[i];

            var ema = sum / period;
            result[period - 1] = ema;

            for (int i = period; i < values.Count; i++)
            {
                ema = (values[i] - ema) * multiplier + ema;
                result[i] = ema;
            }
            return result;
        }

        public decimal?[] CalculateRsi(IReadOnlyList<decimal> closes, int period)
        {
            var result = new decimal?[closes.Count];
            if (closes.Count < period + 1) return result;

            var gains = 0m;
            var losses = 0m;
            for (int i = 1; i <= period; i++)
            {
                var change = closes[i] - closes[i - 1];
                if (change > 0) gains += change;
                else losses -= change;
            }

            var avgGain = gains / period;
            var avgLoss = losses / period;
            result[period] = ComputeRsi(avgGain, avgLoss);

            for (int i = period + 1; i < closes.Count; i++)
            {
                var change = closes[i] - closes[i - 1];
                var gain = change > 0 ? change : 0m;
                var loss = change < 0 ? -change : 0m;
                avgGain = (avgGain * (period - 1) + gain) / period;
                avgLoss = (avgLoss * (period - 1) + loss) / period;
                result[i] = ComputeRsi(avgGain, avgLoss);
            }
            return result;
        }

        public (decimal?[] Macd, decimal?[] Signal, decimal?[] Histogram) CalculateMacd(
            IReadOnlyList<decimal> closes, int fastPeriod, int slowPeriod, int signalPeriod)
        {
            var emaFast = CalculateEma(closes, fastPeriod);
            var emaSlow = CalculateEma(closes, slowPeriod);

            var macdLine = new decimal?[closes.Count];
            for (int i = 0; i < closes.Count; i++)
            {
                if (emaFast[i].HasValue && emaSlow[i].HasValue)
                    macdLine[i] = emaFast[i]!.Value - emaSlow[i]!.Value;
            }

            var signalLine = new decimal?[closes.Count];
            var histogram = new decimal?[closes.Count];

            var firstIndex = Array.FindIndex(macdLine, v => v.HasValue);
            if (firstIndex < 0) return (macdLine, signalLine, histogram);

            var macdValues = macdLine.Skip(firstIndex).Where(v => v.HasValue).Select(v => v!.Value).ToArray();
            if (macdValues.Length < signalPeriod) return (macdLine, signalLine, histogram);

            var emaSignal = CalculateEma(macdValues, signalPeriod);
            for (int i = 0; i < emaSignal.Length; i++)
            {
                if (emaSignal[i].HasValue)
                {
                    var globalIdx = firstIndex + i;
                    signalLine[globalIdx] = emaSignal[i];
                    histogram[globalIdx] = macdLine[globalIdx]!.Value - emaSignal[i]!.Value;
                }
            }
            return (macdLine, signalLine, histogram);
        }

        public IReadOnlyList<IndicatorSnapshot> BuildSnapshots(
            IReadOnlyList<Candle> candles, IndicatorSettings settings)
        {
            var closes = candles.Select(c => c.Close).ToArray();

            var rsi = CalculateRsi(closes, settings.RsiPeriod);
            var (macd, signal, histogram) = CalculateMacd(closes, settings.MacdFast, settings.MacdSlow, settings.MacdSignal);
            var emaFast = CalculateEma(closes, settings.EmaFastPeriod);
            var emaSlow = CalculateEma(closes, settings.EmaSlowPeriod);

            var result = new IndicatorSnapshot[candles.Count];
            for (int i = 0; i < candles.Count; i++)
            {
                result[i] = new IndicatorSnapshot(
                    Time: candles[i].Time,
                    Close: candles[i].Close,
                    Rsi: rsi[i],
                    Macd: macd[i],
                    MacdSignal: signal[i],
                    MacdHistogram: histogram[i],
                    EmaFast: emaFast[i],
                    EmaSlow: emaSlow[i]);
            }
            return result;
        }

        private static decimal ComputeRsi(decimal avgGain, decimal avgLoss)
        {
            if (avgGain == 0 && avgLoss == 0) return 50m;
            if (avgLoss == 0) return 100m;
            var rs = avgGain / avgLoss;
            return 100m - (100m / (1m + rs));
        }
    }
}
