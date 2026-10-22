using System.ComponentModel.DataAnnotations;

namespace TraderBot.Application.Backtesting;

public sealed record BacktestOptions
{
    [Range(1000, 10_000_000)] public decimal InitialDeposit { get; init; } = 10_000m;

    [Range(10, 1000)] public int MaxHoldBars { get; init; } = 200;
}
