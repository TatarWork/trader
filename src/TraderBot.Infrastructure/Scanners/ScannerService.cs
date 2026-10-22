using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TraderBot.Application.Abstractions;
using TraderBot.Application.Indicators;
using TraderBot.Application.Risk;
using TraderBot.Application.Risk.Interfaces;
using TraderBot.Application.Risk.Models;
using TraderBot.Domain.Configuration;
using TraderBot.Domain.Enums;
using TraderBot.Domain.Extensions;
using TraderBot.Domain.Models;

namespace TraderBot.Infrastructure.Scanners;

public sealed class ScannerService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ITinkoffClient _client;
    private readonly IIndicatorCalculator _calc;
    private readonly ITrendFilter _trend;
    private readonly ISetupZone _setup;
    private readonly IEntryTrigger _entry;
    private readonly IPositionSizer _sizer;
    private readonly IRiskGuard _risk;
    private readonly ISignalNotifier _notifier;
    private readonly DataCollectorOptions _collectorOpts;
    private readonly LiveScannerOptions _scannerOpts;
    private readonly IndicatorSettings _indicator;
    private readonly RiskOptions _riskOpts;
    private readonly ILogger<ScannerService> _logger;

    private readonly Dictionary<string, DateTime> _lastSignalTimes = new(StringComparer.OrdinalIgnoreCase);

    public ScannerService(
        IServiceScopeFactory scopeFactory,
        ITinkoffClient client,
        IIndicatorCalculator calc,
        ITrendFilter trend,
        ISetupZone setup,
        IEntryTrigger entry,
        IPositionSizer sizer,
        IRiskGuard risk,
        ISignalNotifier notifier,
        IOptions<DataCollectorOptions> collectorOpts,
        IOptions<LiveScannerOptions> scannerOpts,
        IOptions<IndicatorSettings> indicator,
        IOptions<RiskOptions> riskOpts,
        ILogger<ScannerService> logger)
    {
        _scopeFactory = scopeFactory;
        _client = client;
        _calc = calc;
        _trend = trend;
        _setup = setup;
        _entry = entry;
        _sizer = sizer;
        _risk = risk;
        _notifier = notifier;
        _collectorOpts = collectorOpts.Value;
        _scannerOpts = scannerOpts.Value;
        _indicator = indicator.Value;
        _riskOpts = riskOpts.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation(
            "ScannerService started. Tickers: {Tickers}, interval {Interval}min, deposit {Deposit:F0}",
            string.Join(",", _collectorOpts.Tickers), _scannerOpts.ScanIntervalMinutes, _scannerOpts.Deposit);

        _risk.ResetForNewDay(_scannerOpts.Deposit);
        await LoadLastSignalTimesAsync(stoppingToken);

        try { await ScanAllAsync(stoppingToken); }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Initial scan failed");
        }

        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(_scannerOpts.ScanIntervalMinutes));
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try { await ScanAllAsync(stoppingToken); }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogError(ex, "Scan cycle failed");
                }
            }
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("ScannerService stopping");
        }
    }

    public async Task ScanNowAsync(CancellationToken ct)
    {
        _logger.LogInformation("Manual scan triggered");
        await ScanAllAsync(ct);
    }

    private async Task LoadLastSignalTimesAsync(CancellationToken ct)
    {
        foreach (var ticker in _collectorOpts.Tickers)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var repo = scope.ServiceProvider.GetRequiredService<ISignalRepository>();
                var last = await repo.GetLastSignalTimeAsync(ticker, ct);
                if (last.HasValue)
                {
                    _lastSignalTimes[ticker] = last.Value;
                    _logger.LogDebug("Restored last signal for {Ticker}: {Time}", ticker, last);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not restore last signal for {Ticker}", ticker);
            }
        }
    }

    private async Task ScanAllAsync(CancellationToken ct)
    {
        foreach (var ticker in _collectorOpts.Tickers)
        {
            try { await ScanTickerAsync(ticker, ct); }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Scan {Ticker} failed", ticker);
            }
        }
    }

    private async Task ScanTickerAsync(string ticker, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var entryTfMin = _indicator.EntryTimeframe.ToMinutes();
        var from = now.AddMinutes(-entryTfMin * (_scannerOpts.LookbackBars + 50));

        var h2 = await _client.GetHistoricalCandlesAsync(ticker, from, now, _indicator.TrendTimeframe, ct);
        var m30 = await _client.GetHistoricalCandlesAsync(ticker, from, now, _indicator.SetupTimeframe, ct);
        var m5 = await _client.GetHistoricalCandlesAsync(ticker, from, now, _indicator.EntryTimeframe, ct);

        if (m5.Count < 50 || h2.Count < _indicator.EmaFastPeriod + 5 || m30.Count < 5)
        {
            _logger.LogDebug("Skip {Ticker}: insufficient data (H2={H2}, M30={M30}, M5={M5})",
                ticker, h2.Count, m30.Count, m5.Count);
            return;
        }

        var h2Snap = _calc.BuildSnapshots(h2, _indicator);
        var m30Snap = _calc.BuildSnapshots(m30, _indicator);
        var m5Snap = _calc.BuildSnapshots(m5, _indicator);

        var lastIdx = m5.Count - 1;
        if (lastIdx < 1) return;

        var signalTime = m5[lastIdx].Time;

        if (_lastSignalTimes.TryGetValue(ticker, out var last) && signalTime <= last)
            return;

        _lastSignalTimes[ticker] = signalTime;

        if (!_trend.IsUptrend(h2Snap[^1]))
        {
            _logger.LogTrace("Skip {Ticker}: trend filter failed", ticker);
            return;
        }

        if (!_setup.Evaluate(m30Snap[^1]).InZone)
        {
            _logger.LogTrace("Skip {Ticker}: setup zone failed", ticker);
            return;
        }

        var windowSize = _indicator.VolumeAvgPeriod + 1;
        var start = Math.Max(0, lastIdx - windowSize + 1);
        var window = m5.Skip(start).Take(lastIdx - start + 1).ToList();
        var entry = _entry.TryDetect(window, m5Snap[lastIdx], m5Snap[lastIdx - 1]);

        if (!entry.Triggered) return;

        if (m5Snap[lastIdx].Atr is null) return;
        var atr = m5Snap[lastIdx].Atr!.Value;
        var (stopDist, _) = StopCalculator.ComputeStopDist(ticker, entry.EntryPrice, atr, _riskOpts);
        var stopPrice = entry.EntryPrice - stopDist;
        var takePercent = _riskOpts.TakeLong;

        if (!_risk.CanTrade)
        {
            _logger.LogInformation("SIGNAL {Ticker} {Time:HH:mm} rejected by risk: {Reason}",
                ticker, signalTime, _risk.BlockReason);
            return;
        }

        PositionPlan plan;
        try
        {
            plan = _sizer.Calculate(_scannerOpts.Deposit, entry.EntryPrice, stopPrice, takePercent, TradeDirection.Long);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning("Position sizing failed for {Ticker}: {Message}", ticker, ex.Message);
            return;
        }

        var signal = new SetupSignalRecord
        {
            Ticker = ticker,
            SignalTime = signalTime,
            Direction = TradeDirection.Long,
            Phase = TradePhase.Continuation,
            EntryPrice = entry.EntryPrice,
            StopPrice = stopPrice,
            TakePrice = plan.TakePrice,
            Quantity = plan.Quantity,
            Atr = atr,
            RsiFast = m5Snap[lastIdx].RsiFast ?? 0,
            Vwap = m5Snap[lastIdx].Vwap ?? 0,
            ExpectedProfit = plan.ExpectedProfitAtTake,
            MaxLoss = plan.MaxLossAtStop,
            Status = "New",
            CreatedAt = DateTime.UtcNow
        };

        using var saveScope = _scopeFactory.CreateScope();
        var repo = saveScope.ServiceProvider.GetRequiredService<ISignalRepository>();
        var saved = await repo.TrySaveAsync(signal, ct);

        if (saved)
        {
            _logger.LogInformation(
                "🎯 SIGNAL {Ticker} {Time:yyyy-MM-dd HH:mm} LONG entry={Entry:F2} stop={Stop:F2} take={Take:F2} qty={Qty} RSI={Rsi:F1}",
                ticker, signalTime, entry.EntryPrice, stopPrice, plan.TakePrice, plan.Quantity, signal.RsiFast);

            // SignalR push
            await _notifier.NotifySignalAsync(signal, ct);
        }
    }
}
