using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TraderBot.Application.Abstractions;
using TraderBot.Domain.Models;

namespace TraderBot.Infrastructure.Persistence;

public sealed class SignalRepository : ISignalRepository
{
    private readonly AppDbContext _db;
    private readonly ILogger<SignalRepository> _logger;

    public SignalRepository(AppDbContext db, ILogger<SignalRepository> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<bool> TrySaveAsync(SetupSignalRecord signal, CancellationToken ct = default)
    {
        var exists = await _db.SetupSignals
            .AnyAsync(s => s.Ticker == signal.Ticker && s.SignalTime == signal.SignalTime, ct);
        if (exists)
        {
            _logger.LogDebug("Signal duplicate {Ticker} {Time}, skipping", signal.Ticker, signal.SignalTime);
            return false;
        }

        _db.SetupSignals.Add(signal);
        try
        {
            await _db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException?.Message.Contains("duplicate key") == true)
        {
            _logger.LogWarning("Duplicate-key race on {Ticker} {Time}, ignoring", signal.Ticker, signal.SignalTime);
            return false;
        }
    }

    public async Task<IReadOnlyList<SetupSignalRecord>> GetRecentAsync(int limit, CancellationToken ct = default)
    {
        return await _db.SetupSignals
            .OrderByDescending(s => s.CreatedAt)
            .Take(limit)
            .ToListAsync(ct);
    }

    public async Task<DateTime?> GetLastSignalTimeAsync(string ticker, CancellationToken ct = default)
    {
        return await _db.SetupSignals
            .Where(s => s.Ticker == ticker)
            .OrderByDescending(s => s.SignalTime)
            .Select(s => (DateTime?)s.SignalTime)
            .FirstOrDefaultAsync(ct);
    }
}