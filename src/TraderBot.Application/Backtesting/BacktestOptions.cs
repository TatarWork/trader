using System.ComponentModel.DataAnnotations;

namespace TraderBot.Application.Backtesting
{
    public sealed record BacktestOptions
    {
        [Range(1000, 10_000_000)] public decimal InitialDeposit { get; init; } = 10_000m;

        /// <summary>Максимум баров в позиции. 15 × Min5 = 75 минут. Если импульс не развился — выходим.</summary>
        [Range(1, 500)] public int MaxHoldBars { get; init; } = 15;
    }
}
