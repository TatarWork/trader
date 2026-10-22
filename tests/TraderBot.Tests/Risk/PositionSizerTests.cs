using Microsoft.Extensions.Options;
using TraderBot.Application.Risk.Implemetations;
using TraderBot.Application.Risk.Interfaces;
using TraderBot.Domain.Configuration;
using TraderBot.Domain.Enums;

namespace TraderBot.Tests.Risk;

public class PositionSizerTests
{
    private static IPositionSizer CreateSizer(RiskOptions? opts = null)
        => new PositionSizer(Options.Create(opts ?? new RiskOptions()));

    [Fact]
    public void Long_ReferenceExample_MatchesSpec()
    {
        var plan = CreateSizer().Calculate(10_000m, 376.8m, 375.48m, 0.015m, TradeDirection.Long);
        Assert.Equal(58, plan.Quantity);
        Assert.Equal(375.48m, plan.StopPrice);
        Assert.InRange(plan.TakePrice, 382.4m, 382.5m);
        Assert.InRange(plan.MaxLossAtStop, 98m, 99m);
        Assert.InRange(plan.LeverageUsed, 2.18m, 2.19m);
        Assert.InRange(plan.NetRR, 3.0m, 3.2m);
    }

    [Fact]
    public void WiderAtrStop_LowerQuantity()
    {
        var sizer = CreateSizer();
        var narrow = sizer.Calculate(10_000m, 376.8m, 375.48m, 0.015m, TradeDirection.Long);
        var wide = sizer.Calculate(10_000m, 376.8m, 374.92m, 0.015m, TradeDirection.Long);
        Assert.True(wide.Quantity < narrow.Quantity);
    }

    [Fact]
    public void TwoStops_FitDailyLimit()
    {
        var plan = CreateSizer().Calculate(10_000m, 376.8m, 375.48m, 0.015m, TradeDirection.Long);
        Assert.True(2 * plan.MaxLossAtStop <= 10_000m * 0.02m);
    }

    [Fact]
    public void StopOnWrongSide_Throws()
    {
        var sizer = CreateSizer();
        Assert.Throws<InvalidOperationException>(() =>
            sizer.Calculate(10_000m, 376.8m, 380m, 0.015m, TradeDirection.Long));
    }

    [Fact]
    public void SmallDeposit_Throws()
    {
        var sizer = CreateSizer();
        Assert.Throws<InvalidOperationException>(() =>
            sizer.Calculate(100m, 376.8m, 375.48m, 0.015m, TradeDirection.Long));
    }

    [Fact]
    public void Short_SymmetricToLong()
    {
        var sizer = CreateSizer();
        var longPlan = sizer.Calculate(10_000m, 376.8m, 375.48m, 0.015m, TradeDirection.Long);
        var shortPlan = sizer.Calculate(10_000m, 376.8m, 378.12m, 0.015m, TradeDirection.Short);
        Assert.Equal(longPlan.Quantity, shortPlan.Quantity);
        Assert.True(shortPlan.StopPrice > shortPlan.EntryPrice);
        Assert.True(shortPlan.TakePrice < shortPlan.EntryPrice);
    }
}
