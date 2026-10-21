using TraderBot.Domain.Enums;

namespace TraderBot.Application.Risk.Models
{
    /// <summary>
    /// Результат расчёта позиции. Immutable-снапшот: qty, цены входа/стопа/тейка,
    /// плечо, ожидаемые убыток и прибыль. NetRR считается как отношение прибыли к убытку
    /// после комиссий — именно этот коэффициент имеет смысл в торговле.
    /// </summary>
    public sealed record PositionPlan(
        int Quantity,
        decimal EntryPrice,
        decimal StopPrice,
        decimal TakePrice,
        TradeDirection Direction,
        decimal Notional,
        decimal LeverageUsed,
        decimal MaxLossAtStop,
        decimal ExpectedProfitAtTake)
    {
        public decimal NetRR => MaxLossAtStop > 0 ? ExpectedProfitAtTake / MaxLossAtStop : 0;
    }
}
