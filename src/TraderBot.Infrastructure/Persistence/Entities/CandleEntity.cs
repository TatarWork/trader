using TraderBot.Domain.Enums;

namespace TraderBot.Infrastructure.Persistence.Entities
{
    public sealed class CandleEntity
    {
        public long Id { get; set; }

        public string Ticker { get; set; } = "";

        public TimeFrame Timeframe { get; set; }

        public DateTime Time { get; set; }

        public decimal Open { get; set; }

        public decimal High { get; set; }

        public decimal Low { get; set; }

        public decimal Close { get; set; }

        public long Volume { get; set; }

        public bool IsComplete { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
