using Google.Protobuf.WellKnownTypes;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Collections.Concurrent;
using Tinkoff.InvestApi;
using Tinkoff.InvestApi.V1;
using TraderBot.Application.Abstractions;
using TraderBot.Domain.Configuration;
using TraderBot.Domain.Enums;
using DomainCandle = TraderBot.Domain.Models.Candle;

namespace TraderBot.Infrastructure.Tinkoff
{
    public sealed class TinkoffClient : ITinkoffClient
    {
        private readonly InvestApiClient _client;
        private readonly ILogger<TinkoffClient> _logger;
        private readonly ConcurrentDictionary<string, string> _uidCache = new(StringComparer.OrdinalIgnoreCase);

        public TinkoffClient(IOptions<TinkoffOptions> options, ILogger<TinkoffClient> logger)
        {
            _logger = logger;
            var opts = options.Value;
            var settings = new InvestApiSettings
            {
                AccessToken = opts.Token,
                Sandbox = opts.Sandbox,
                AppName = opts.AppName
            };
            _client = InvestApiClientFactory.Create(settings);
            _logger.LogInformation("TinkoffClient initialized (Sandbox={Sandbox})", opts.Sandbox);
        }

        public async Task<string> GetInstrumentUidAsync(string ticker, CancellationToken ct = default)
        {
            if (_uidCache.TryGetValue(ticker, out var cached))
                return cached;

            var request = new FindInstrumentRequest { Query = ticker };
            var response = await _client.Instruments.FindInstrumentAsync(request, cancellationToken: ct);

            var candidates = response.Instruments
                .Where(i => i.Ticker.Equals(ticker, StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (candidates.Count == 0)
                throw new InvalidOperationException($"Инструмент '{ticker}' не найден");

            // Для акций MOEX основной режим — TQBR. Если его нет — берём первый попавшийся.
            var instrument = candidates.FirstOrDefault(i => i.ClassCode == "TQBR") ?? candidates[0];

            _uidCache[ticker] = instrument.Uid;
            _logger.LogDebug("Resolved {Ticker} → UID {Uid}", ticker, instrument.Uid);

            return instrument.Uid;
        }

        public async Task<IReadOnlyList<DomainCandle>> GetHistoricalCandlesAsync(
    string ticker, DateTime from, DateTime to, TimeFrame timeframe, CancellationToken ct = default)
        {
            var uid = await GetInstrumentUidAsync(ticker, ct);
            var interval = MapTimeFrame(timeframe);
            var step = TimeSpan.FromMinutes(TfToMinutes(timeframe) * 500); // Tinkoff лимит ~500 свечей/запрос

            var allCandles = new List<DomainCandle>();
            var cursor = from;

            while (cursor < to)
            {
                var chunkTo = cursor.Add(step);
                if (chunkTo > to) chunkTo = to;

                var request = new GetCandlesRequest
                {
                    InstrumentId = uid,
                    From = Timestamp.FromDateTime(cursor.ToUniversalTime()),
                    To = Timestamp.FromDateTime(chunkTo.ToUniversalTime()),
                    Interval = interval
                };

                var response = await _client.MarketData.GetCandlesAsync(request, cancellationToken: ct);

                if (response.Candles.Count > 0)
                {
                    allCandles.AddRange(response.Candles.Select(c => new DomainCandle(
                        Time: c.Time.ToDateTime(),
                        Open: ToDecimal(c.Open),
                        High: ToDecimal(c.High),
                        Low: ToDecimal(c.Low),
                        Close: ToDecimal(c.Close),
                        Volume: c.Volume,
                        IsComplete: c.IsComplete)));
                }

                cursor = chunkTo;
            }

            // Убираем дубли по Time (могут попасть на стыке чанков)
            var result = allCandles
                .GroupBy(c => c.Time)
                .Select(g => g.First())
                .OrderBy(c => c.Time)
                .ToList();

            _logger.LogDebug("Loaded {Count} candles {Ticker} {From:u}..{To:u} ({Interval})",
                result.Count, ticker, from, to, timeframe);

            return result;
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

        public async Task<decimal> GetLastPriceAsync(string ticker, CancellationToken ct = default)
        {
            var uid = await GetInstrumentUidAsync(ticker, ct);
            var request = new GetLastPricesRequest { InstrumentId = { uid }, LastPriceType = LastPriceType.LastPriceExchange };
            var response = await _client.MarketData.GetLastPricesAsync(request, cancellationToken: ct);

            var price = response.LastPrices.FirstOrDefault()
                ?? throw new InvalidOperationException($"Нет цены для {ticker}");
            return ToDecimal(price.Price);
        }

        private static decimal ToDecimal(Quotation q) => q.Units + q.Nano / 1_000_000_000m;

        private static CandleInterval MapTimeFrame(TimeFrame tf) => tf switch
        {
            TimeFrame.Min1 => CandleInterval._1Min,
            TimeFrame.Min5 => CandleInterval._5Min,
            TimeFrame.Min15 => CandleInterval._15Min,
            TimeFrame.Min30 => CandleInterval._30Min,
            TimeFrame.Hour1 => CandleInterval.Hour,
            TimeFrame.Hour2 => CandleInterval._2Hour,
            TimeFrame.Hour4 => CandleInterval._4Hour,
            TimeFrame.Day1 => CandleInterval.Day,
            _ => throw new ArgumentOutOfRangeException(nameof(tf), tf, "Unsupported timeframe")
        };
    }
}
