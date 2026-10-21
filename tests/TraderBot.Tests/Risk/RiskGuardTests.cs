using Microsoft.Extensions.Options;
using TraderBot.Application.Risk.Implemetations;
using TraderBot.Application.Risk.Interfaces;
using TraderBot.Domain.Configuration;
using TraderBot.Domain.Enums;

namespace TraderBot.Tests;

public class RiskGuardTests
{
    private static IRiskGuard CreateGuard(RiskOptions? opts = null, decimal deposit = 10_000m)
    {
        var guard = new RiskGuard(Options.Create(opts ?? new RiskOptions()));
        guard.ResetForNewDay(deposit);
        return guard;
    }

    [Fact]
    public void TwoConsecutiveStops_Blocks()
    {
        // Правило «2 стопа подряд → терминал закрыт».
        // После первого стопа торговля ещё разрешена, после второго — блок.
        var guard = CreateGuard();
        Assert.True(guard.RegisterTrade(TradeOutcome.Stop, -98.4m));
        Assert.False(guard.RegisterTrade(TradeOutcome.Stop, -98.4m));
    }

    [Fact]
    public void WinResetsStopCounter()
    {
        // Прибыльная сделка сбрасывает счётчик стопов.
        // Даже после стопа, если взять тейк — торговля снова разрешена.
        var guard = CreateGuard();
        guard.RegisterTrade(TradeOutcome.Stop, -98.4m);
        guard.RegisterTrade(TradeOutcome.Take, 196.6m);
        Assert.True(guard.CanTrade);
        Assert.Equal(0, guard.ConsecutiveStops);
    }

    [Fact]
    public void DailyLossLimit_Blocks()
    {
        // Один большой убыток (250 ₽) превышает дневной лимит (200 ₽ = 2% от 10 000)
        var guard = CreateGuard();
        guard.RegisterTrade(TradeOutcome.Stop, -250m);
        Assert.False(guard.CanTrade);
    }

    [Fact]
    public void ThreeTrades_Blocks()
    {
        // Лимит 3 сделки в день — независимо от результата.
        // После третьей сделки торговля блокируется даже без убытков.
        var guard = CreateGuard();
        guard.RegisterTrade(TradeOutcome.Take, 100m);
        guard.RegisterTrade(TradeOutcome.Take, 100m);
        Assert.True(guard.CanTrade);
        guard.RegisterTrade(TradeOutcome.Take, 100m);
        Assert.False(guard.CanTrade);
    }

    [Fact]
    public void ResetForNewDay_ClearsState()
    {
        // Утром сбрасываем счётчики, базовый депозит теперь 9 803 ₽.
        // После блокировки ResetForNewDay возвращает торговлю.
        var guard = CreateGuard();
        guard.RegisterTrade(TradeOutcome.Stop, -98.4m);
        guard.RegisterTrade(TradeOutcome.Stop, -98.4m);
        Assert.False(guard.CanTrade);

        guard.ResetForNewDay(9_803m);
        Assert.True(guard.CanTrade);
        Assert.Equal(0, guard.ConsecutiveStops);
        Assert.Equal(0, guard.TradesToday);
    }

    [Fact]
    public void NotInitialized_Blocks()
    {
        // Без ResetForNewDay гард блокирует торговлю — защита от «забыли инициализировать».
        var guard = new RiskGuard(Options.Create(new RiskOptions()));
        Assert.False(guard.CanTrade);
        Assert.Contains("Not initialized", guard.BlockReason);
    }

    [Fact]
    public void RegisterTrade_BeforeInitialize_Throws()
    {
        // Регистрация сделки без ResetForNewDay — ошибка программиста.
        var guard = new RiskGuard(Options.Create(new RiskOptions()));
        Assert.Throws<InvalidOperationException>(() => guard.RegisterTrade(TradeOutcome.Stop, -100m));
    }
}
