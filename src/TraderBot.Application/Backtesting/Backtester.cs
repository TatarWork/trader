using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TraderBot.Application.Abstractions;
using TraderBot.Application.Indicators;
using TraderBot.Application.Risk.Implemetations;
using TraderBot.Application.Risk.Interfaces;
using TraderBot.Application.Risk.Models;
using TraderBot.Domain.Configuration;
using TraderBot.Domain.Enums;
using TraderBot.Domain.Extensions;
using TraderBot.Domain.Models;

namespace TraderBot.Application.Backtesting;

/// <summary>
/// Бэктестер mean-reversion LONG-стратегии (v1).
/// Сессия: 07:00–23:00 МСК = 04:00–20:00 UTC. Последний вход: 22:40 МСК (19:40 UTC).
/// EOD close: 22:50 МСК (19:50 UTC) — принудительный выход, чтобы не держать ночь.
/// </summary>
public sealed class Backtester : IBacktester
{
    private const int SessionStartMinutesUtc = 4 * 60;
    private const int SessionLastEntryMinutesUtc = 19 * 60 + 40;
    private const int EodCloseMinutesUtc = 19 * 60 + 50;

    private readonly ICandleStore _store;
    private readonly IIndicatorCalculator _calc;
    private readonly ITrendFilter _trend;
    private readonly ISetupZone _setup;
    private readonly IEntryTrigger _entry;
    private readonly IPositionSizer _sizer;
    private readonly RiskOptions _risk;
    private readonly IndicatorSettings _indicator;
    private readonly ILogger<Backtester> _logger;

    public Backtester(
        ICandleStore store,
        IIndicatorCalculator calc,
        ITrendFilter trend,
        ISetupZone setup,
        IEntryTrigger entry,
        IPositionSizer sizer,
        IOptions<RiskOptions> risk,
        IOptions<IndicatorSettings> indicator,
        ILogger<Backtester> logger)
    {
        _store = store;
        _calc = calc;
        _trend = trend;
        _setup = setup;
        _entry = entry;
        _sizer = sizer;
        _risk = risk.Value;
        _indicator = indicator.Value;
        _logger = logger;
    }

    public async Task<BacktestResult> RunAsync(
        string ticker, DateTime from, DateTime to,
        BacktestOptions options, CancellationToken ct = default)
    {
        var loadFrom = from.AddDays(-10);

        var hour2 = await _store.GetRangeAsync(ticker, _indicator.TrendTimeframe, loadFrom, to, ct);
        var min30 = await _store.GetRangeAsync(ticker, _indicator.SetupTimeframe, loadFrom, to, ct);
        var min5 = await _store.GetRangeAsync(ticker, _indicator.EntryTimeframe, from, to, ct);

        _logger.LogInformation(
            "Backtest {Ticker} {From:yyyy-MM-dd}..{To:yyyy-MM-dd}: H2={H2}, M30={M30}, M5={M5}",
            ticker, from, to, hour2.Count, min30.Count, min5.Count);

        if (min5.Count < 100) throw new InvalidOperationException($"Not enough Min5 data: {min5.Count}");
        if (hour2.Count < _indicator.EmaFastPeriod + 5) throw new InvalidOperationException($"Not enough Hour2: {hour2.Count}");

        var hour2Snap = _calc.BuildSnapshots(hour2, _indicator);
        var min30Snap = _calc.BuildSnapshots(min30, _indicator);
        var min5Snap = _calc.BuildSnapshots(min5, _indicator);

        var risk = new RiskGuard(Options.Create(_risk));
        var trades = new List<BacktestTrade>();
        decimal deposit = options.InitialDeposit;
        decimal peak = deposit;
        decimal maxDd = 0;
        DateTime? currentDay = null;

        // ── DEBUG: счётчики отказов по фильтрам ──
        int totalBars = 0, inSession = 0, riskOk = 0, trendOk = 0, setupOk = 0, entryOk = 0;
        int rejectedByTrend = 0, rejectedBySetup = 0, rejectedByEntry = 0;
        int rejectedRsi = 0, rejectedBb = 0, rejectedBullish = 0, rejectedRange = 0, rejectedVolume = 0, rejectedVwap = 0, rejectedNotReady = 0;

        int i = 0, h2Ptr = -1, m30Ptr = -1;
        var trendTfMin = _indicator.TrendTimeframe.ToMinutes();
        var setupTfMin = _indicator.SetupTimeframe.ToMinutes();

        while (i < min5.Count - 1)
        {
            var bar = min5[i];
            totalBars++;

            var barMinutes = bar.Time.Hour * 60 + bar.Time.Minute;
            if (barMinutes < SessionStartMinutesUtc || barMinutes > SessionLastEntryMinutesUtc) { i++; continue; }
            inSession++;

            var day = bar.Time.Date;
            if (currentDay != day) { risk.ResetForNewDay(deposit); currentDay = day; }
            if (!risk.CanTrade) { i++; continue; }
            riskOk++;

            while (h2Ptr + 1 < hour2.Count && hour2[h2Ptr + 1].Time.AddMinutes(trendTfMin) <= bar.Time) h2Ptr++;
            while (m30Ptr + 1 < min30.Count && min30[m30Ptr + 1].Time.AddMinutes(setupTfMin) <= bar.Time) m30Ptr++;
            if (h2Ptr < 0 || m30Ptr < 0) { i++; continue; }

            // Экран 1
            if (!_trend.IsUptrend(hour2Snap[h2Ptr])) { rejectedByTrend++; i++; continue; }
            trendOk++;

            // Экран 2
            if (!_setup.Evaluate(min30Snap[m30Ptr]).InZone) { rejectedBySetup++; i++; continue; }
            setupOk++;

            // Экран 3
            var windowSize = Math.Max(_indicator.VolumeAvgPeriod, _indicator.BbPeriod) + 1;
            var window = GetWindow(min5, i, windowSize);
            var entryCheck = _entry.TryDetect(window, min5Snap[i]);

            // ── DEBUG: разбор причины отказа EntryTrigger по тексту Reason ──
            if (!entryCheck.Triggered)
            {
                var reason = entryCheck.Reason ?? "";
                if (reason.Contains("Indicators not ready")) rejectedNotReady++;
                else if (reason.Contains("RSI fast") || reason.Contains("RSI(7)")) rejectedRsi++;
                else if (reason.Contains("Not bullish")) rejectedBullish++;
                else if (reason.Contains("top 30%")) rejectedRange++;
                else if (reason.Contains("volume")) rejectedVolume++;
                else if (reason.Contains("VWAP")) rejectedVwap++;

                rejectedByEntry++;
                i++;
                continue;
            }
            entryOk++;

            // Вход следующим баром
            var entryBar = min5[i + 1];
            var entryMinutes = entryBar.Time.Hour * 60 + entryBar.Time.Minute;
            if (entryMinutes < SessionStartMinutesUtc || entryMinutes > SessionLastEntryMinutesUtc) { i++; continue; }

            var entryPrice = entryBar.Open;
            if (min5Snap[i].Atr is null) { i++; continue; }

            var atr = min5Snap[i].Atr!.Value;
            var stopDist = Math.Max(atr * _risk.AtrStopMultiplier, _risk.MinStopPercent * entryPrice);
            var stopPrice = entryPrice - stopDist;
            var takePercent = _risk.TakeLong;

            PositionPlan plan;
            try { plan = _sizer.Calculate(deposit, entryPrice, stopPrice, takePercent, TradeDirection.Long); }
            catch (InvalidOperationException) { i++; continue; }

            var eodTime = entryBar.Time.Date.AddMinutes(EodCloseMinutesUtc);
            var (exitIdx, exitPrice, outcome) = SimulateExit(
                min5, i + 1, plan.StopPrice, plan.TakePrice, options.MaxHoldBars, eodTime);
            if (exitIdx < 0) break;

            var exitBar = min5[exitIdx];
            var pnl = PositionSizer.CalcPnl(TradeDirection.Long, entryPrice, exitPrice, plan.Quantity, _risk.CommissionPerSide);

            var depositBefore = deposit;
            deposit += pnl;
            peak = Math.Max(peak, deposit);
            if (peak > 0) maxDd = Math.Max(maxDd, (peak - deposit) / peak);

            trades.Add(new BacktestTrade(
                SignalTime: bar.Time,
                EntryTime: entryBar.Time,
                ExitTime: exitBar.Time,
                EntryPrice: entryPrice,
                ExitPrice: exitPrice,
                Quantity: plan.Quantity,
                Direction: TradeDirection.Long,
                Phase: TradePhase.Continuation,
                Outcome: outcome,
                Pnl: pnl,
                PnlPercent: depositBefore > 0 ? pnl / depositBefore : 0));

            risk.RegisterTrade(outcome, pnl);
            i = exitIdx + 1;
        }

        // ── DEBUG: сводка фильтров ──
        _logger.LogInformation("=== DEBUG filter stats ===");
        _logger.LogInformation(
            "Min5 bars: total={Total}, in-session={InSession}, risk-ok={RiskOk}",
            totalBars, inSession, riskOk);
        _logger.LogInformation(
            "Passed trend: {Trend} (rejected {RT}) -> passed setup: {Setup} (rejected {RS}) -> passed entry: {Entry} (rejected {RE})",
            trendOk, rejectedByTrend, setupOk, rejectedBySetup, entryOk, rejectedByEntry);
        _logger.LogInformation(
            "Entry rejections: notReady={NotReady}, RSI={Rsi}, NotBullish={Bull}, Range={Range}, Volume={Volume}, VWAP={Vwap}",
rejectedNotReady, rejectedRsi, rejectedBullish, rejectedRange, rejectedVolume, rejectedVwap);

        return ComputeResult(ticker, from, to, options.InitialDeposit, deposit, trades, maxDd);
    }

    private static (int Idx, decimal Price, TradeOutcome Outcome) SimulateExit(
        IReadOnlyList<Candle> candles, int startIdx, decimal stop, decimal take, int maxHold, DateTime eodUtc)
    {
        for (int j = startIdx; j < candles.Count && j - startIdx <= maxHold; j++)
        {
            var bar = candles[j];
            if (bar.Time >= eodUtc) return (j, bar.Open, TradeOutcome.Manual);
            if (bar.Low <= stop) return (j, stop, TradeOutcome.Stop);
            if (bar.High >= take) return (j, take, TradeOutcome.Take);
        }
        var lastIdx = Math.Min(startIdx + maxHold, candles.Count - 1);
        return lastIdx >= startIdx
            ? (lastIdx, candles[lastIdx].Close, TradeOutcome.Manual)
            : (-1, 0, TradeOutcome.Manual);
    }

    private static IReadOnlyList<Candle> GetWindow(IReadOnlyList<Candle> candles, int endIdx, int size)
    {
        var start = Math.Max(0, endIdx - size + 1);
        return candles.Skip(start).Take(endIdx - start + 1).ToList();
    }

    private static BacktestResult ComputeResult(
        string ticker, DateTime from, DateTime to,
        decimal initialDeposit, decimal finalDeposit,
        IReadOnlyList<BacktestTrade> trades, decimal maxDd)
    {
        var wins = trades.Where(t => t.Pnl > 0).ToList();
        var losses = trades.Where(t => t.Pnl < 0).ToList();
        var grossProfit = wins.Sum(t => t.Pnl);
        var grossLoss = Math.Abs(losses.Sum(t => t.Pnl));
        var netPnl = finalDeposit - initialDeposit;

        return new BacktestResult(
            Ticker: ticker, From: from, To: to,
            InitialDeposit: initialDeposit, FinalDeposit: finalDeposit,
            TotalTrades: trades.Count,
            WinningTrades: wins.Count, LosingTrades: losses.Count,
            WinRate: trades.Count > 0 ? (decimal)wins.Count / trades.Count : 0,
            GrossProfit: grossProfit, GrossLoss: grossLoss,
            ProfitFactor: grossLoss > 0 ? grossProfit / grossLoss : (grossProfit > 0 ? 999m : 0m),
            NetPnl: netPnl,
            NetPnlPercent: initialDeposit > 0 ? netPnl / initialDeposit : 0,
            MaxDrawdownPercent: maxDd,
            AvgWin: wins.Count > 0 ? grossProfit / wins.Count : 0,
            AvgLoss: losses.Count > 0 ? grossLoss / losses.Count : 0,
            Trades: trades);
    }
}
