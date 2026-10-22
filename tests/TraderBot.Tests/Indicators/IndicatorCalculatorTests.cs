using TraderBot.Application.Indicators;
using TraderBot.Domain.Models;

namespace TraderBot.Tests;

public class IndicatorCalculatorTests
{
    private readonly IIndicatorCalculator _calc = new IndicatorCalculator();

    [Fact]
    public void Ema_ConstantValues_ReturnsSameValue()
    {
        var values = Enumerable.Repeat(100m, 20).ToList();
        var ema = _calc.CalculateEma(values, 5);
        Assert.Null(ema[3]);
        Assert.Equal(100m, ema[4]);
        Assert.Equal(100m, ema[19]);
    }

    [Fact]
    public void Ema_KnownSequence_MatchesManual()
    {
        var values = new[] { 1m, 2m, 3m, 4m, 5m, 6m, 7m };
        var ema = _calc.CalculateEma(values, 3);
        Assert.Null(ema[0]);
        Assert.Equal(2m, ema[2]);
        Assert.Equal(3m, ema[3]);
        Assert.Equal(6m, ema[6]);
    }

    [Fact]
    public void Rsi_AllRising_Returns100()
    {
        var closes = Enumerable.Range(1, 30).Select(i => (decimal)i).ToList();
        var rsi = _calc.CalculateRsi(closes, 14);
        Assert.Null(rsi[13]);
        Assert.Equal(100m, rsi[14]);
    }

    [Fact]
    public void Rsi_AllFalling_Returns0()
    {
        var closes = Enumerable.Range(1, 30).Select(i => 100m - i).ToList();
        var rsi = _calc.CalculateRsi(closes, 14);
        Assert.Equal(0m, rsi[14]);
    }

    [Fact]
    public void Rsi_FlatMarket_Returns50()
    {
        var closes = Enumerable.Repeat(100m, 30).ToList();
        var rsi = _calc.CalculateRsi(closes, 14);
        Assert.Equal(50m, rsi[14]);
    }

    [Fact]
    public void Macd_HistogramEqualsMacdMinusSignal()
    {
        var closes = Enumerable.Range(1, 60).Select(i => 100m + (i % 7) - (i % 5)).ToList();
        var (macd, signal, hist) = _calc.CalculateMacd(closes, 12, 26, 9);
        for (int i = 0; i < closes.Count; i++)
        {
            if (hist[i].HasValue)
            {
                Assert.True(macd[i].HasValue);
                Assert.True(signal[i].HasValue);
                Assert.Equal(macd[i]!.Value - signal[i]!.Value, hist[i]!.Value, precision: 6);
            }
        }
    }

    [Fact]
    public void Bollinger_ConstantValues_AllBandsEqualSma()
    {
        var closes = Enumerable.Repeat(100m, 25).ToList();
        var (upper, middle, lower) = _calc.CalculateBollinger(closes, 20, 2m);
        Assert.Null(middle[18]);
        Assert.Equal(100m, middle[19]);
        Assert.Equal(100m, upper[19]);
        Assert.Equal(100m, lower[19]);
    }

    [Fact]
    public void Bollinger_KnownSequence_MatchesManual()
    {
        var closes = new[] { 1m, 2m, 3m, 4m, 5m };
        var (upper, middle, lower) = _calc.CalculateBollinger(closes, 5, 2m);
        Assert.Equal(3m, middle[4]);
        Assert.InRange(upper[4]!.Value, 5.82m, 5.83m);
        Assert.InRange(lower[4]!.Value, 0.17m, 0.18m);
    }

    [Fact]
    public void Atr_ConstantBars_EqualsBarRange()
    {
        var candles = Enumerable.Range(0, 20)
            .Select(i => new Candle(DateTime.UtcNow.AddMinutes(i * 5), 100m, 101m, 99m, 100m, 1000, true))
            .ToList();
        var atr = _calc.CalculateAtr(candles, 14);
        Assert.Equal(2m, atr[13]);
        Assert.Equal(2m, atr[19]);
    }

    [Fact]
    public void Atr_GapDown_TrueRangeIncludesGap()
    {
        var candles = new List<Candle>
        {
            new(DateTime.UtcNow, 100m, 101m, 99m, 100m, 1000, true),
            new(DateTime.UtcNow.AddMinutes(5), 96m, 98m, 95m, 96m, 1500, true),
        };
        var atr = _calc.CalculateAtr(candles, 2);
        Assert.Equal(3.5m, atr[1]);
    }

    [Fact]
    public void Vwap_SingleSession_AccumulatesCorrectly()
    {
        var t = new DateTime(2026, 10, 20, 7, 0, 0, DateTimeKind.Utc);
        var candles = new List<Candle>
        {
            new(t, 100m, 101m, 99m, 100m, 1000, true),
            new(t.AddMinutes(5), 101m, 102m, 100m, 101m, 1000, true),
            new(t.AddMinutes(10), 102m, 103m, 101m, 102m, 1000, true),
        };
        var vwap = _calc.CalculateVwap(candles);
        Assert.Equal(100m, vwap[0]);
        Assert.Equal(100.5m, vwap[1]);
        Assert.Equal(101m, vwap[2]);
    }

    [Fact]
    public void Vwap_NewTradingDay_ResetsAccumulator()
    {
        var day1 = new DateTime(2026, 10, 20, 10, 0, 0, DateTimeKind.Utc);
        var day2 = new DateTime(2026, 10, 21, 5, 0, 0, DateTimeKind.Utc);
        var candles = new List<Candle>
        {
            new(day1, 100m, 101m, 99m, 100m, 1000, true),
            new(day2, 200m, 202m, 198m, 200m, 1000, true),
        };
        var vwap = _calc.CalculateVwap(candles);
        Assert.Equal(100m, vwap[0]);
        Assert.Equal(200m, vwap[1]);
    }
}
