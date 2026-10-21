using TraderBot.Application.Indicators;

namespace TraderBot.Tests;

public class IndicatorCalculatorTests
{
    private readonly IIndicatorCalculator _calc = new IndicatorCalculator();

    // ─────────────── EMA ───────────────

    [Fact]
    public void Ema_ConstantValues_ReturnsSameValue()
    {
        // Все значения = 100 → EMA(5) на каждом баре после периода = 100.
        // До периода EMA = null (недостаточно данных).
        var values = Enumerable.Repeat(100m, 20).ToList();
        var ema = _calc.CalculateEma(values, period: 5);

        Assert.Null(ema[3]);        // до периода — null
        Assert.Equal(100m, ema[4]); // первое значение = SMA первых 5 = 100
        Assert.Equal(100m, ema[19]);
    }

    [Fact]
    public void Ema_KnownSequence_MatchesManualCalculation()
    {
        // values = [1,2,3,4,5,6,7], period=3
        // SMA первых 3 = (1+2+3)/3 = 2 → EMA[2] = 2
        // multiplier = 2/(3+1) = 0.5
        // EMA[3] = (4 - 2) * 0.5 + 2 = 3
        // EMA[4] = (5 - 3) * 0.5 + 3 = 4
        // EMA[5] = (6 - 4) * 0.5 + 4 = 5
        // EMA[6] = (7 - 5) * 0.5 + 5 = 6
        var values = new[] { 1m, 2m, 3m, 4m, 5m, 6m, 7m };
        var ema = _calc.CalculateEma(values, period: 3);

        Assert.Null(ema[0]);
        Assert.Null(ema[1]);
        Assert.Equal(2m, ema[2]);
        Assert.Equal(3m, ema[3]);
        Assert.Equal(4m, ema[4]);
        Assert.Equal(5m, ema[5]);
        Assert.Equal(6m, ema[6]);
    }

    // ─────────────── RSI (Wilder) ───────────────

    [Fact]
    public void Rsi_AllRising_Returns100()
    {
        // Монотонный рост → avgLoss = 0 → RSI = 100 (крайняя перекупленность).
        var closes = Enumerable.Range(1, 30).Select(i => (decimal)i).ToList();
        var rsi = _calc.CalculateRsi(closes, period: 14);

        Assert.Null(rsi[13]);           // до period — null
        Assert.Equal(100m, rsi[14]);    // первое значение после периода
        Assert.Equal(100m, rsi[29]);
    }

    [Fact]
    public void Rsi_AllFalling_Returns0()
    {
        // Монотонное падение → avgGain = 0 → RSI = 0 (крайняя перепроданность).
        var closes = Enumerable.Range(1, 30).Select(i => 100m - i).ToList();
        var rsi = _calc.CalculateRsi(closes, period: 14);

        Assert.Null(rsi[13]);
        Assert.Equal(0m, rsi[14]);
        Assert.Equal(0m, rsi[29]);
    }

    [Fact]
    public void Rsi_FlatMarket_Returns50()
    {
        // Нет движения → avgGain = avgLoss = 0 → RSI = 50 (нейтрально).
        var closes = Enumerable.Repeat(100m, 30).ToList();
        var rsi = _calc.CalculateRsi(closes, period: 14);

        Assert.Equal(50m, rsi[14]);
        Assert.Equal(50m, rsi[29]);
    }

    [Fact]
    public void Rsi_WithinValidRange()
    {
        // Непараметрический тест: RSI всегда в [0, 100], при смешанных движениях — между 0 и 100.
        var closes = Enumerable.Range(1, 60)
            .Select(i => 100m + (i % 7) - (i % 5))
            .ToList();
        var rsi = _calc.CalculateRsi(closes, period: 14);

        foreach (var r in rsi.Where(v => v.HasValue))
        {
            Assert.InRange(r!.Value, 0m, 100m);
        }
    }

    // ─────────────── MACD ───────────────

    [Fact]
    public void Macd_HistogramEqualsMacdMinusSignal()
    {
        // Структурное свойство MACD: histogram = macdLine − signalLine на каждом баре,
        // где оба значения не null. Если нарушено — реализация сломана.
        var closes = Enumerable.Range(1, 60)
            .Select(i => 100m + (i % 7) - (i % 5))
            .ToList();

        var (macd, signal, hist) = _calc.CalculateMacd(closes, 12, 26, 9);

        Assert.Equal(closes.Count, macd.Length);
        Assert.Equal(closes.Count, signal.Length);
        Assert.Equal(closes.Count, hist.Length);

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
}
