using Microsoft.Extensions.Options;
using TraderBot.Domain.Configuration;
using TraderBot.Domain.Models;

namespace TraderBot.Application.Indicators;

/// <summary>
/// Экран 2 (Min30): нет перекупленности сверху — есть место для роста.
/// Условие: RSI(14) &lt; RsiLongMax (60).
/// </summary>
public sealed class SetupZone : ISetupZone
{
    private readonly IndicatorSettings _cfg;
    public SetupZone(IOptions<IndicatorSettings> opts) => _cfg = opts.Value;

    public SetupZoneResult Evaluate(IndicatorSnapshot current)
    {
        if (!current.Rsi.HasValue)
            return new(false, "RSI(14) not ready");

        if (current.Rsi.Value >= _cfg.RsiLongMax)
            return new(false, $"RSI(14) {current.Rsi:F1} >= {_cfg.RsiLongMax:F0}");

        return new(true, null);
    }
}
