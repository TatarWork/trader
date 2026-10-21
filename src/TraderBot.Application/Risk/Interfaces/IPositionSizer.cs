using TraderBot.Application.Risk.Models;
using TraderBot.Domain.Enums;

namespace TraderBot.Application.Risk.Interfaces
{
    public interface IPositionSizer
    {
        /// <summary>
        /// Рассчитать план сделки: количество акций, стоп, тейк, плечо, ожидаемые P&L.
        /// Бросает InvalidOperationException, если позиция слишком мала для депозита.
        /// </summary>
        PositionPlan Calculate(decimal deposit, decimal entryPrice, TradePhase phase, TradeDirection direction);
    }
}
