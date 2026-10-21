using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TraderBot.Application.Abstractions;
using TraderBot.Domain.Enums;
using TraderBot.Domain.Models;
using TraderBot.Infrastructure.Persistence.Entities;

namespace TraderBot.Infrastructure.Persistence
{
    public sealed class CandleStore : ICandleStore
    {
        private readonly AppDbContext _db;
        private readonly ILogger<CandleStore> _logger;

        public CandleStore(AppDbContext db, ILogger<CandleStore> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task<DateTime?> GetLastCandleTimeAsync(
            string ticker, TimeFrame tf, CancellationToken ct = default)
        {
            return await _db.Candles
                .Where(c => c.Ticker == ticker && c.Timeframe == tf)
                .OrderByDescending(c => c.Time)
                .Select(c => (DateTime?)c.Time)
                .FirstOrDefaultAsync(ct);
        }

        public async Task<int> UpsertAsync(
            string ticker, TimeFrame tf, IReadOnlyList<Candle> candles, CancellationToken ct = default)
        {
            if (candles.Count == 0) return 0;

            var existing = await _db.Candles
                .Where(c => c.Ticker == ticker && c.Timeframe == tf)
                .Select(c => c.Time)
                .ToHashSetAsync(ct);

            var newOnes = candles.Where(c => !existing.Contains(c.Time)).ToList();
            if (newOnes.Count == 0) return 0;

            var now = DateTime.UtcNow;
            foreach (var c in newOnes)
            {
                _db.Candles.Add(new CandleEntity
                {
                    Ticker = ticker,
                    Timeframe = tf,
                    Time = NormalizeToUtc(c.Time),
                    Open = c.Open,
                    High = c.High,
                    Low = c.Low,
                    Close = c.Close,
                    Volume = c.Volume,
                    IsComplete = c.IsComplete,
                    CreatedAt = now
                });
            }

            try
            {
                await _db.SaveChangesAsync(ct);
                _logger.LogInformation("Inserted {Count} candles {Ticker}/{Tf}", newOnes.Count, ticker, tf);
                return newOnes.Count;
            }
            catch (DbUpdateException ex) when (ex.InnerException?.Message.Contains("duplicate key") == true)
            {
                _logger.LogWarning("Duplicate-key race on {Ticker}/{Tf}, ignoring", ticker, tf);
                return 0;
            }
        }

        public async Task<IReadOnlyList<Candle>> GetRangeAsync(string ticker, TimeFrame tf, DateTime from, DateTime to, CancellationToken ct = default)
        {
            from = NormalizeToUtc(from);
            to = NormalizeToUtc(to);

            return await _db.Candles
                .Where(c => c.Ticker == ticker && c.Timeframe == tf && c.Time >= from && c.Time <= to)
                .OrderBy(c => c.Time)
                .Select(c => new Candle(c.Time, c.Open, c.High, c.Low, c.Close, c.Volume, c.IsComplete))
                .ToListAsync(ct);
        }

        private static DateTime NormalizeToUtc(DateTime dt) => dt.Kind switch
        {
            DateTimeKind.Utc => dt,
            DateTimeKind.Local => dt.ToUniversalTime(),
            _ => DateTime.SpecifyKind(dt, DateTimeKind.Utc)   // Unspecified → считаем UTC
        };

        public async Task<IReadOnlyList<(string Ticker, TimeFrame Timeframe, int Count, DateTime LastTime)>>
            GetSummaryAsync(CancellationToken ct = default)
        {
            var rows = await _db.Candles
                .GroupBy(c => new { c.Ticker, c.Timeframe })
                .Select(g => new
                {
                    g.Key.Ticker,
                    g.Key.Timeframe,
                    Count = g.Count(),
                    LastTime = g.Max(c => c.Time)
                })
                .ToListAsync(ct);

            return rows.Select(r => (r.Ticker, r.Timeframe, r.Count, r.LastTime)).ToList();
        }
    }
}
