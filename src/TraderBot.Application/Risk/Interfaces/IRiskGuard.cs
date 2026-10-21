using TraderBot.Domain.Enums;

namespace TraderBot.Application.Risk.Interfaces
{
    public interface IRiskGuard
    {
        bool CanTrade { get; }

        string? BlockReason { get; }

        int TradesToday { get; }

        int ConsecutiveStops { get; }

        decimal DailyPnl { get; }

        /// <summary>
        /// Сброс на новый торговый день. Обязателен перед RegisterTrade.
        /// </summary>
        void ResetForNewDay(decimal startOfDayDeposit);

        /// <summary>
        /// Регистрирует закрытую сделку. Возвращает новый флаг CanTrade.
        /// </summary>
        bool RegisterTrade(TradeOutcome outcome, decimal pnl);
    }
}
