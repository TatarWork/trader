using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TraderBot.Application.Abstractions;
using TraderBot.Domain.Configuration;
using TraderBot.Domain.Enums;
using TraderBot.Infrastructure.Persistence;

namespace TraderBot.Infrastructure.Collectors
{
    /// <summary>
    /// Наполняет БД свечами. При старте — backfill (или catch-up от последней сохранённой),
    /// затем инкрементальный опрос каждые PollIntervalMinutes.
    /// Таймфреймы: Hour2 (тренд), Min30 (подготовка), Min5 (вход).
    /// CandleStore — Scoped, поэтому для каждой операции создаём новый scope.
    /// </summary>
    public sealed class DataCollector : BackgroundService
    {
        private static readonly TimeFrame[] Timeframes =
        {
            TimeFrame.Hour2,
            TimeFrame.Min30,
            TimeFrame.Min5
        };

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ITinkoffClient _client;
        private readonly DataCollectorOptions _collectorOptions;
        private readonly ILogger<DataCollector> _logger;

        public DataCollector(
            IServiceScopeFactory scopeFactory,
            ITinkoffClient client,
            IOptions<DataCollectorOptions> collectorOptions,
            ILogger<DataCollector> logger)
        {
            _scopeFactory = scopeFactory;
            _client = client;
            _collectorOptions = collectorOptions.Value;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation(
                "DataCollector started. Tickers: {Tickers}, poll {Poll}min, backfill {Days}d",
                string.Join(",", _collectorOptions.Tickers), _collectorOptions.PollIntervalMinutes, _collectorOptions.BackfillDays);

            try
            {
                await CatchUpAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Initial catch-up failed, continuing with polls");
            }

            using var timer = new PeriodicTimer(TimeSpan.FromMinutes(_collectorOptions.PollIntervalMinutes));

            try
            {
                while (await timer.WaitForNextTickAsync(stoppingToken))
                {
                    try
                    {
                        await IncrementalAsync(stoppingToken);
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        _logger.LogError(ex, "Incremental poll failed");
                    }
                }
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("DataCollector stopping");
            }
        }

        /// <summary>
        /// Догоняет пропущенное: если данных нет — грузит BackfillDays назад,
        /// если есть — от последней сохранённой свечи.
        /// </summary>
        private async Task CatchUpAsync(CancellationToken ct)
        {
            var now = DateTime.UtcNow;
            var defaultFrom = now.AddDays(-_collectorOptions.BackfillDays);

            foreach (var ticker in _collectorOptions.Tickers)
            {
                foreach (var tf in Timeframes)
                {
                    try
                    {
                        using var scope = _scopeFactory.CreateScope();
                        var store = scope.ServiceProvider.GetRequiredService<CandleStore>();

                        var last = await store.GetLastCandleTimeAsync(ticker, tf, ct);
                        var from = last.HasValue
                            ? last.Value.AddMinutes(-TfToMinutes(tf))
                            : defaultFrom;

                        if (from >= now)
                        {
                            _logger.LogDebug("Skip {Ticker}/{Tf}: already up to date", ticker, tf);
                            continue;
                        }

                        var candles = await _client.GetHistoricalCandlesAsync(ticker, from, now, tf, ct);
                        var inserted = await store.UpsertAsync(ticker, tf, candles, ct);

                        _logger.LogInformation(
                            "CatchUp {Ticker}/{Tf}: from={From:yyyy-MM-dd HH:mm} fetched {Fetched}, inserted {Inserted}",
                            ticker, tf, from, candles.Count, inserted);
                    }
                    catch (Grpc.Core.RpcException ex) when (ex.StatusCode == Grpc.Core.StatusCode.ResourceExhausted)
                    {
                        _logger.LogWarning("CatchUp {Ticker}/{Tf}: rate-limited or history limit, skipping chunk",
                            ticker, tf);
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        _logger.LogError(ex, "CatchUp {Ticker}/{Tf} failed", ticker, tf);
                    }
                }
            }
        }

        private async Task IncrementalAsync(CancellationToken ct)
        {
            var now = DateTime.UtcNow;

            foreach (var ticker in _collectorOptions.Tickers)
            {
                foreach (var tf in Timeframes)
                {
                    try
                    {
                        using var scope = _scopeFactory.CreateScope();
                        var store = scope.ServiceProvider.GetRequiredService<CandleStore>();

                        var from = now.AddMinutes(-TfToMinutes(tf) * _collectorOptions.IncrementalLookback);
                        var candles = await _client.GetHistoricalCandlesAsync(ticker, from, now, tf, ct);
                        var inserted = await store.UpsertAsync(ticker, tf, candles, ct);

                        if (inserted > 0)
                            _logger.LogDebug("Incremental {Ticker}/{Tf}: +{Inserted}", ticker, tf, inserted);
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        _logger.LogError(ex, "Incremental {Ticker}/{Tf} failed", ticker, tf);
                    }
                }
            }
        }

        private static int TfToMinutes(TimeFrame tf) => tf switch
        {
            TimeFrame.Min1 => 1,
            TimeFrame.Min5 => 5,
            TimeFrame.Min15 => 15,
            TimeFrame.Min30 => 30,
            TimeFrame.Hour1 => 60,
            TimeFrame.Hour2 => 120,
            TimeFrame.Hour4 => 240,
            TimeFrame.Day1 => 1440,
            _ => 5
        };
    }
}
