using TraderBot.Domain.Enums;
using DomainCandle = TraderBot.Domain.Models.Candle;

namespace TraderBot.Application.Abstractions
{
    public interface ITinkoffClient
    {
        /// <summary>UID инструмента по тикеру. Кэшируется в реализации.</summary>
        Task<string> GetInstrumentUidAsync(string ticker, CancellationToken ct = default);

        /// <summary>Исторические свечи за период. Отсортированы по времени.</summary>
        Task<IReadOnlyList<DomainCandle>> GetHistoricalCandlesAsync(
            string ticker, DateTime from, DateTime to, TimeFrame timeframe, CancellationToken ct = default);

        /// <summary>Цена последней сделки.</summary>
        Task<decimal> GetLastPriceAsync(string ticker, CancellationToken ct = default);
    }
}
