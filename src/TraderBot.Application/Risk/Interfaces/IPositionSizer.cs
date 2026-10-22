using TraderBot.Application.Risk.Models;
using TraderBot.Domain.Enums;

namespace TraderBot.Application.Risk.Interfaces
{
    public interface IPositionSizer
    {
        /// <summary>
        /// Рассчитать план: qty, stop, take, RR. Стоп и take задаются вызывающей стороной
        /// (для ATR-стопа) — PosSizer только соблюдает риск-бюджет и лимит плеча.
        /// </summary>
        PositionPlan Calculate(
            decimal deposit,
            decimal entryPrice,
            decimal stopPrice,
            decimal takePercent,
            TradeDirection direction);
    }
}
