using TraderBot.Domain.Enums;
using TraderBot.Domain.Models;

namespace TraderBot.Application.Abstractions
{
    public interface ICandleStore
    {
        Task<DateTime?> GetLastCandleTimeAsync(string ticker, TimeFrame tf, CancellationToken ct = default);

        Task<int> UpsertAsync(string ticker, TimeFrame tf, IReadOnlyList<Candle> candles, CancellationToken ct = default);

        Task<IReadOnlyList<Candle>> GetRangeAsync(string ticker, TimeFrame tf, DateTime from, DateTime to, CancellationToken ct = default);
    }
}
