using TraderBot.Domain.Configuration;
using TraderBot.Domain.Models;

namespace TraderBot.Application.Indicators;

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

    private static decimal ComputeRsi(decimal avgGain, decimal avgLoss)
    {
        if (avgGain == 0 && avgLoss == 0) return 50m;
        if (avgLoss == 0) return 100m;
        var rs = avgGain / avgLoss;
        return 100m - (100m / (1m + rs));
    }

    public (decimal?[] Macd, decimal?[] Signal, decimal?[] Histogram) CalculateMacd(
        IReadOnlyList<decimal> closes, int fastPeriod, int slowPeriod, int signalPeriod)
    {
        var emaFast = CalculateEma(closes, fastPeriod);
        var emaSlow = CalculateEma(closes, slowPeriod);

        var macdLine = new decimal?[closes.Count];
        for (int i = 0; i < closes.Count; i++)
            if (emaFast[i].HasValue && emaSlow[i].HasValue)
                macdLine[i] = emaFast[i]!.Value - emaSlow[i]!.Value;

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
                var g = firstIndex + i;
                signalLine[g] = emaSignal[i];
                histogram[g] = macdLine[g]!.Value - emaSignal[i]!.Value;
            }
        }
        return (macdLine, signalLine, histogram);
    }

    public (decimal?[] Upper, decimal?[] Middle, decimal?[] Lower) CalculateBollinger(
        IReadOnlyList<decimal> closes, int period, decimal stdDevMultiplier)
    {
        var upper = new decimal?[closes.Count];
        var middle = new decimal?[closes.Count];
        var lower = new decimal?[closes.Count];
        if (closes.Count < period) return (upper, middle, lower);

        for (int i = period - 1; i < closes.Count; i++)
        {
            var sum = 0m;
            for (int j = i - period + 1; j <= i; j++) sum += closes[j];
            var sma = sum / period;
            middle[i] = sma;

            var varianceSum = 0m;
            for (int j = i - period + 1; j <= i; j++)
            {
                var diff = closes[j] - sma;
                varianceSum += diff * diff;
            }
            var stdDev = (decimal)Math.Sqrt((double)(varianceSum / period));
            upper[i] = sma + stdDevMultiplier * stdDev;
            lower[i] = sma - stdDevMultiplier * stdDev;
        }
        return (upper, middle, lower);
    }

    public decimal?[] CalculateAtr(IReadOnlyList<Candle> candles, int period)
    {
        var result = new decimal?[candles.Count];
        if (candles.Count < period) return result;   // ← фикс: было period + 1

        var trs = new decimal[candles.Count];
        trs[0] = candles[0].High - candles[0].Low;
        for (int i = 1; i < candles.Count; i++)
        {
            var h = candles[i].High;
            var l = candles[i].Low;
            var prevC = candles[i - 1].Close;
            trs[i] = Math.Max(h - l, Math.Max(Math.Abs(h - prevC), Math.Abs(l - prevC)));
        }

        var sum = 0m;
        for (int i = 0; i < period; i++) sum += trs[i];
        var atr = sum / period;
        result[period - 1] = atr;

        for (int i = period; i < candles.Count; i++)
        {
            atr = (atr * (period - 1) + trs[i]) / period;
            result[i] = atr;
        }
        return result;
    }

    public decimal?[] CalculateVwap(IReadOnlyList<Candle> candles)
    {
        var result = new decimal?[candles.Count];
        DateOnly? currentTradingDay = null;
        decimal cumPv = 0;
        long cumV = 0;

        for (int i = 0; i < candles.Count; i++)
        {
            var c = candles[i];
            var tradingDay = DateOnly.FromDateTime(c.Time.AddHours(-4));
            if (currentTradingDay != tradingDay)
            {
                cumPv = 0;
                cumV = 0;
                currentTradingDay = tradingDay;
            }

            var tp = (c.High + c.Low + c.Close) / 3m;
            cumPv += tp * c.Volume;
            cumV += c.Volume;
            result[i] = cumV > 0 ? cumPv / cumV : null;
        }
        return result;
    }

    public IReadOnlyList<IndicatorSnapshot> BuildSnapshots(
        IReadOnlyList<Candle> candles, IndicatorSettings settings)
    {
        var closes = candles.Select(c => c.Close).ToArray();

        var rsi = CalculateRsi(closes, settings.RsiPeriod);
        var rsiFast = CalculateRsi(closes, settings.RsiFastPeriod);
        var (macd, signal, histogram) = CalculateMacd(closes, settings.MacdFast, settings.MacdSlow, settings.MacdSignal);
        var emaFast = CalculateEma(closes, settings.EmaFastPeriod);
        var emaSlow = CalculateEma(closes, settings.EmaSlowPeriod);
        var (bbUpper, bbMiddle, bbLower) = CalculateBollinger(closes, settings.BbPeriod, settings.BbStdDevMultiplier);
        var atr = CalculateAtr(candles, settings.AtrPeriod);
        var vwap = CalculateVwap(candles);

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
                EmaSlow: emaSlow[i],
                RsiFast: rsiFast[i],
                BbUpper: bbUpper[i],
                BbMiddle: bbMiddle[i],
                BbLower: bbLower[i],
                Atr: atr[i],
                Vwap: vwap[i]);
        }
        return result;
    }
}
