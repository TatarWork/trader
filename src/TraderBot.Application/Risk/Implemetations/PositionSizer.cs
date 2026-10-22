using Microsoft.Extensions.Options;
using TraderBot.Application.Risk.Interfaces;
using TraderBot.Application.Risk.Models;
using TraderBot.Domain.Configuration;
using TraderBot.Domain.Enums;

namespace TraderBot.Application.Risk.Implemetations
{
    public sealed class PositionSizer : IPositionSizer
    {
        private readonly RiskOptions _cfg;
        public PositionSizer(IOptions<RiskOptions> options) => _cfg = options.Value;

        public PositionPlan Calculate(
            decimal deposit,
            decimal entryPrice,
            decimal stopPrice,
            decimal takePercent,
            TradeDirection direction)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(deposit, nameof(deposit));
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(entryPrice, nameof(entryPrice));
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(stopPrice, nameof(stopPrice));
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(takePercent, nameof(takePercent));

            var c = _cfg.CommissionPerSide;

            var priceLoss = direction == TradeDirection.Long
                ? entryPrice - stopPrice
                : stopPrice - entryPrice;
            if (priceLoss <= 0)
                throw new InvalidOperationException(
                    $"Stop not on correct side: {direction}, entry={entryPrice:F2}, stop={stopPrice:F2}");

            var feesPerShare = (entryPrice + stopPrice) * c;
            var lossPerShare = priceLoss + feesPerShare;

            var riskBudget = deposit * _cfg.MaxRiskPerTrade;
            var qByRisk = riskBudget / lossPerShare;
            var qByLeverage = _cfg.MaxLeverage * deposit / entryPrice;

            var rawQty = Math.Min(qByRisk, qByLeverage);
            var qty = (int)(Math.Floor(rawQty / _cfg.LotSize) * _cfg.LotSize);

            if (qty <= 0)
                throw new InvalidOperationException(
                    $"Position too small: D={deposit:F2}, entry={entryPrice:F2}, stop={stopPrice:F2}, qty={rawQty:F2}");

            var takePrice = direction == TradeDirection.Long
                ? entryPrice * (1 + takePercent)
                : entryPrice * (1 - takePercent);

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

        public static decimal CalcPnl(
            TradeDirection dir, decimal entry, decimal exit, int qty, decimal commPerSide)
        {
            var gross = dir == TradeDirection.Long ? (exit - entry) * qty : (entry - exit) * qty;
            var commissions = (entry + exit) * qty * commPerSide;
            return gross - commissions;
        }
    }
}
