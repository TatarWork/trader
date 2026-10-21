using Microsoft.Extensions.Options;
using TraderBot.Application.Risk.Interfaces;
using TraderBot.Application.Risk.Models;
using TraderBot.Domain.Configuration;
using TraderBot.Domain.Enums;

namespace TraderBot.Application.Risk.Implemetations
{
    public sealed class PositionSizer : IPositionSizer
    {
        private readonly RiskOptions _riskConfig;

        public PositionSizer(IOptions<RiskOptions> options) => _riskConfig = options.Value;

        public PositionPlan Calculate(decimal deposit, decimal entryPrice, TradePhase phase, TradeDirection direction)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(deposit, nameof(deposit));
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(entryPrice, nameof(entryPrice));

            var s = _riskConfig.StopPercent;
            var c = _riskConfig.CommissionPerSide;
            var t = _riskConfig.TakeFor(phase);

            // Q = R×D / (P×(s + 2c)) — риск-бюджет
            var riskBudget = deposit * _riskConfig.MaxRiskPerTrade;
            var lossPerShare = entryPrice * (s + 2 * c);
            var qByRisk = riskBudget / lossPerShare;

            // Q = L×D / P — лимит плеча
            var qByLeverage = _riskConfig.MaxLeverage * deposit / entryPrice;

            var rawQty = Math.Min(qByRisk, qByLeverage);
            var qty = (int)(Math.Floor(rawQty / _riskConfig.LotSize) * _riskConfig.LotSize);

            if (qty <= 0)
                throw new InvalidOperationException(
                    $"Position too small: deposit={deposit:F2}, P={entryPrice:F2}, rawQty={rawQty:F2}, lot={_riskConfig.LotSize}");

            var stopPrice = direction == TradeDirection.Long ? entryPrice * (1 - s) : entryPrice * (1 + s);
            var takePrice = direction == TradeDirection.Long ? entryPrice * (1 + t) : entryPrice * (1 - t);

            var lossAtStop = CalcPnl(direction, entryPrice, stopPrice, qty, c);
            var profitAtTake = CalcPnl(direction, entryPrice, takePrice, qty, c);

            return new PositionPlan(
                Quantity: qty,
                EntryPrice: entryPrice,
                StopPrice: stopPrice,
                TakePrice: takePrice,
                Direction: direction,
                Notional: qty * entryPrice,
                LeverageUsed: qty * entryPrice / deposit,
                MaxLossAtStop: -lossAtStop,
                ExpectedProfitAtTake: profitAtTake);
        }

        /// <summary>
        /// Net P&L по сделке с учётом комиссий с обеих сторон.
        /// </summary>
        public static decimal CalcPnl(TradeDirection dir, decimal entry, decimal exit, int qty, decimal commPerSide)
        {
            var gross = dir == TradeDirection.Long ? (exit - entry) * qty : (entry - exit) * qty;
            var commissions = (entry + exit) * qty * commPerSide;
            return gross - commissions;
        }
    }
}
