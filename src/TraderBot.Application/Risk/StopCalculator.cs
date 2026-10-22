using TraderBot.Domain.Configuration;

namespace TraderBot.Application.Risk;

/// <summary>Общий расчёт тик-сайзов и стоп-дистанций для Backtester и ScannerService.</summary>
public static class StopCalculator
{
    public static decimal GetTickSize(string ticker) => ticker.ToUpperInvariant() switch
    {
        "LKOH" => 1.00m,
        "OZON" => 0.50m,
        _ => 0.01m
    };

    /// <summary>Стоп = max(ATR-стоп, %-стоп, ticks-стоп).</summary>
    public static (decimal StopDist, string Reason) ComputeStopDist(
        string ticker, decimal entryPrice, decimal atr, RiskOptions risk)
    {
        var atrStop = atr * risk.AtrStopMultiplier;
        var percentStop = risk.MinStopPercent * entryPrice;
        var ticksStop = risk.MinStopTicks * GetTickSize(ticker);

        var max = Math.Max(Math.Max(atrStop, percentStop), ticksStop);
        var reason = max == atrStop ? "ATR"
                   : max == percentStop ? "Percent"
                   : "Ticks";
        return (max, reason);
    }
}