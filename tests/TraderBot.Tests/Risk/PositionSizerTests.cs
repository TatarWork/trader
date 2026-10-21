using Microsoft.Extensions.Options;
using TraderBot.Application.Risk.Implemetations;
using TraderBot.Application.Risk.Interfaces;
using TraderBot.Domain.Configuration;
using TraderBot.Domain.Enums;

namespace TraderBot.Tests;

public class PositionSizerTests
{
    private static IPositionSizer CreateSizer(RiskOptions? opts = null)
        => new PositionSizer(Options.Create(opts ?? new RiskOptions()));

    [Fact]
    public void ConfigA_ReferenceExample_MatchesSpec()
    {
        var plan = CreateSizer().Calculate(10_000m, 376.8m, TradePhase.Impulse, TradeDirection.Long);

        Assert.Equal(58, plan.Quantity);
        Assert.Equal(375.48m, Math.Round(plan.StopPrice, 2));
        Assert.Equal(380.57m, Math.Round(plan.TakePrice, 2));
        Assert.InRange(plan.MaxLossAtStop, 98m, 99m);
        Assert.InRange(plan.ExpectedProfitAtTake, 196m, 197m);
        Assert.InRange(plan.LeverageUsed, 2.18m, 2.19m);
        Assert.InRange(plan.NetRR, 1.95m, 2.05m);
    }

    [Fact]
    public void ConfigA_TwoStops_FitDailyLimit()
    {
        var plan = CreateSizer().Calculate(10_000m, 376.8m, TradePhase.Impulse, TradeDirection.Long);
        Assert.True(2 * plan.MaxLossAtStop <= 10_000m * 0.02m);
    }

    [Fact]
    public void Correction_HasLowerTake_LowerNetRR()
    {
        var sizer = CreateSizer();
        var impulse = sizer.Calculate(10_000m, 376.8m, TradePhase.Impulse, TradeDirection.Long);
        var correction = sizer.Calculate(10_000m, 376.8m, TradePhase.Correction, TradeDirection.Long);

        Assert.Equal(impulse.Quantity, correction.Quantity);
        Assert.True(correction.TakePrice < impulse.TakePrice);
        Assert.InRange(correction.NetRR, 1.50m, 1.60m);
    }

    [Fact]
    public void LeverageCap_Binds_WhenRiskBudgetTooGenerous()
    {
        var sizer = CreateSizer(new RiskOptions { MaxLeverage = 1.0m });
        var plan = sizer.Calculate(10_000m, 100m, TradePhase.Impulse, TradeDirection.Long);

        Assert.Equal(100, plan.Quantity);
        Assert.True(plan.LeverageUsed <= 1.0m);
    }

    [Fact]
    public void SmallDeposit_Throws()
    {
        var sizer = CreateSizer();
        Assert.Throws<InvalidOperationException>(() =>
            sizer.Calculate(100m, 376.8m, TradePhase.Impulse, TradeDirection.Long));
    }

    [Fact]
    public void Short_SymmetricToLong()
    {
        // SHORT симметричен LONG по количеству акций и ценовому риску,
        // но НЕ по итоговому убытку: комиссия на выходе считается от цены выхода,
        // а стоп у SHORT выше входа → комиссия чуть больше.
        // Разница в пределах 1% — это нормально и физически правильно.
        var sizer = CreateSizer();
        var longPlan = sizer.Calculate(10_000m, 376.8m, TradePhase.Impulse, TradeDirection.Long);
        var shortPlan = sizer.Calculate(10_000m, 376.8m, TradePhase.Impulse, TradeDirection.Short);

        // Количество акций одинаковое (тот же риск-бюджет)
        Assert.Equal(longPlan.Quantity, shortPlan.Quantity);

        // Итоговый убыток отличается меньше чем на 1% из-за комиссии на разных стоп-ценах
        var relativeDiff = Math.Abs(longPlan.MaxLossAtStop - shortPlan.MaxLossAtStop) / longPlan.MaxLossAtStop;
        Assert.True(relativeDiff < 0.01m,
            $"Loss diff too big: LONG={longPlan.MaxLossAtStop:F4}, SHORT={shortPlan.MaxLossAtStop:F4}");

        // Направление: SHORT-стоп выше входа, тейк ниже входа
        Assert.True(shortPlan.StopPrice > shortPlan.EntryPrice,
            $"SHORT stop {shortPlan.StopPrice:F2} must be > entry {shortPlan.EntryPrice:F2}");
        Assert.True(shortPlan.TakePrice < shortPlan.EntryPrice,
            $"SHORT take {shortPlan.TakePrice:F2} must be < entry {shortPlan.EntryPrice:F2}");

        // Ценовой риск (без комиссий) — одинаковый по модулю
        var longPriceRisk = (longPlan.EntryPrice - longPlan.StopPrice) * longPlan.Quantity;
        var shortPriceRisk = (shortPlan.StopPrice - shortPlan.EntryPrice) * shortPlan.Quantity;
        Assert.Equal(longPriceRisk, shortPriceRisk, precision: 2);
    }
}
