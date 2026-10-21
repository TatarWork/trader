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

namespace TraderBot.Application.Backtesting
{
    /// <summary>
    /// Бэктестер трёхэкранной стратегии (вариант B: TrendFilter + SetupZone + EntryTrigger).
    /// Логика:
    /// 1. Грузим Hour2/Min30/Min5 свечи за период (с warmup +10 дней).
    /// 2. Идём по Min5 барам; для каждого находим последние завершённые Hour2/Min30 бары.
    /// 3. Торгуем ТОЛЬКО в основную сессию MOEX (10:00–18:40 МСК = 07:00–15:40 UTC).
    /// 4. Если все три экрана прошли — входим на следующем баре по Open.
    /// 5. Выход по стопу/тейку (или MaxHoldBars по времени).
    /// 6. RiskGuard управляет днём: 2 стопа, 2% дневного убытка, 3 сделки.
    /// 7. Look-ahead bias: сигнал на баре i → вход на i+1, только завершённые старшие бары.
    /// </summary>
    public sealed class Backtester : IBacktester
    {
        // Основная сессия MOEX: 10:00–18:40 МСК = 07:00–15:40 UTC
        private const int SessionStartMinutesUtc = 7 * 60;        // 07:00 UTC
        private const int SessionEndMinutesUtc = 15 * 60 + 40;    // 15:40 UTC

        private readonly ICandleStore _store;
        private readonly IIndicatorCalculator _calc;
        private readonly ITrendFilter _trend;
        private readonly ISetupZone _setup;
        private readonly IEntryTrigger _entry;
        private readonly IPositionSizer _sizer;
        private readonly RiskOptions _riskOpts;
        private readonly IndicatorSettings _indicator;
        private readonly ILogger<Backtester> _logger;

        public Backtester(
            ICandleStore store,
            IIndicatorCalculator calc,
            ITrendFilter trend,
            ISetupZone setup,
            IEntryTrigger entry,
            IPositionSizer sizer,
            IOptions<RiskOptions> riskOpts,
            IOptions<IndicatorSettings> indicator,
            ILogger<Backtester> logger)
        {
            _store = store;
            _calc = calc;
            _trend = trend;
            _setup = setup;
            _entry = entry;
            _sizer = sizer;
            _riskOpts = riskOpts.Value;
            _indicator = indicator.Value;
            _logger = logger;
        }

        public async Task<BacktestResult> RunAsync(
            string ticker, DateTime from, DateTime to,
            BacktestOptions options, CancellationToken ct = default)
        {
            var loadFrom = from.AddDays(-10);   // warmup для Hour2 EMA(13)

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

            var risk = new RiskGuard(Options.Create(_riskOpts));
            var trades = new List<BacktestTrade>();
            decimal deposit = options.InitialDeposit;
            decimal peak = deposit;
            decimal maxDd = 0;
            DateTime? currentDay = null;

            int i = 0, h2Ptr = -1, m30Ptr = -1;
            var trendTfMin = _indicator.TrendTimeframe.ToMinutes();
            var setupTfMin = _indicator.SetupTimeframe.ToMinutes();

            while (i < min5.Count - 1)
            {
                var bar = min5[i];

                // ── ФИЛЬТР ТОРГОВЫХ ЧАСОВ: только основная сессия MOEX ──
                var barMinutes = bar.Time.Hour * 60 + bar.Time.Minute;
                if (barMinutes < SessionStartMinutesUtc || barMinutes > SessionEndMinutesUtc)
                {
                    i++;
                    continue;
                }

                var day = bar.Time.Date;
                if (currentDay != day) { risk.ResetForNewDay(deposit); currentDay = day; }
                if (!risk.CanTrade) { i++; continue; }

                // Продвигаем указатели до последнего завершённого старшего бара
                while (h2Ptr + 1 < hour2.Count && hour2[h2Ptr + 1].Time.AddMinutes(trendTfMin) <= bar.Time) h2Ptr++;
                while (m30Ptr + 1 < min30.Count && min30[m30Ptr + 1].Time.AddMinutes(setupTfMin) <= bar.Time) m30Ptr++;

                if (h2Ptr < 0 || m30Ptr < 1) { i++; continue; }

                // Экран 1: тренд
                if (!_trend.IsUptrend(hour2Snap[h2Ptr])) { i++; continue; }

                // Экран 2: RSI + MACD
                var setup = _setup.Evaluate(min30Snap[m30Ptr], min30Snap[m30Ptr - 1]);
                if (!setup.InZone) { i++; continue; }

                // Экран 3: пробой + объём
                var windowSize = Math.Max(_indicator.BreakoutLookback, _indicator.VolumeAvgPeriod) + 1;
                var window = GetWindow(min5, i, windowSize);
                var entryCheck = _entry.TryDetect(ticker, window);
                if (!entryCheck.Triggered) { i++; continue; }

                // Вход — следующий бар по Open
                var entryBar = min5[i + 1];

                // Проверка: вход не должен попасть вне сессии (если сигнал в 15:35, вход в 15:40 — ок;
                // если сигнал в 15:40, вход в 15:45 — вне сессии, пропускаем)
                var entryMinutes = entryBar.Time.Hour * 60 + entryBar.Time.Minute;
                if (entryMinutes < SessionStartMinutesUtc || entryMinutes > SessionEndMinutesUtc)
                {
                    i++;
                    continue;
                }

                var entryPrice = entryBar.Open;

                PositionPlan plan;
                try { plan = _sizer.Calculate(deposit, entryPrice, setup.Phase, TradeDirection.Long); }
                catch (InvalidOperationException) { i++; continue; }

                var (exitIdx, exitPrice, outcome) = SimulateExit(min5, i + 1, plan.StopPrice, plan.TakePrice, options.MaxHoldBars);
                if (exitIdx < 0) break;

                var exitBar = min5[exitIdx];
                var pnl = PositionSizer.CalcPnl(TradeDirection.Long, entryPrice, exitPrice, plan.Quantity, _riskOpts.CommissionPerSide);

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
                    Phase: setup.Phase,
                    Outcome: outcome,
                    Pnl: pnl,
                    PnlPercent: depositBefore > 0 ? pnl / depositBefore : 0));

                risk.RegisterTrade(outcome, pnl);
                i = exitIdx + 1;
            }

            return ComputeResult(ticker, from, to, options.InitialDeposit, deposit, trades, maxDd);
        }

        /// <summary>
        /// Симуляция выхода: идём по барам от входа, проверяем стоп/тейк.
        /// Одна сделка на бар: если бар касается и стопа, и тейка — считаем стоп первым
        /// (консервативно, без учёта внутрибарового порядка).
        /// Если MaxHoldBars исчерпан — выход по Close последнего бара (Manual).
        /// </summary>
        private static (int Idx, decimal Price, TradeOutcome Outcome) SimulateExit(
            IReadOnlyList<Candle> candles, int startIdx, decimal stop, decimal take, int maxHold)
        {
            for (int j = startIdx; j < candles.Count && j - startIdx <= maxHold; j++)
            {
                var bar = candles[j];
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
                Ticker: ticker,
                From: from,
                To: to,
                InitialDeposit: initialDeposit,
                FinalDeposit: finalDeposit,
                TotalTrades: trades.Count,
                WinningTrades: wins.Count,
                LosingTrades: losses.Count,
                WinRate: trades.Count > 0 ? (decimal)wins.Count / trades.Count : 0,
                GrossProfit: grossProfit,
                GrossLoss: grossLoss,
                ProfitFactor: grossLoss > 0 ? grossProfit / grossLoss : (grossProfit > 0 ? 999m : 0m),
                NetPnl: netPnl,
                NetPnlPercent: initialDeposit > 0 ? netPnl / initialDeposit : 0,
                MaxDrawdownPercent: maxDd,
                AvgWin: wins.Count > 0 ? grossProfit / wins.Count : 0,
                AvgLoss: losses.Count > 0 ? grossLoss / losses.Count : 0,
                Trades: trades);
        }
    }
}
