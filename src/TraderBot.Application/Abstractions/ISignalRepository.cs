using TraderBot.Domain.Models;

namespace TraderBot.Application.Abstractions;

public interface ISignalRepository
{
    Task<bool> TrySaveAsync(SetupSignalRecord signal, CancellationToken ct = default);
    Task<IReadOnlyList<SetupSignalRecord>> GetRecentAsync(int limit, CancellationToken ct = default);
    Task<DateTime?> GetLastSignalTimeAsync(string ticker, CancellationToken ct = default);
}