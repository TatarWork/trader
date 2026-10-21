using TraderBot.Domain.Models;

namespace TraderBot.Application.Indicators
{
    /// <summary>
    /// Экран 2: RSI в зоне 30–50 + MACD-гистограмма растёт.
    /// Возвращает фазу (Impulse / Correction / Continuation) для выбора размера тейка.
    /// </summary>
    public interface ISetupZone
    {
        SetupZoneResult Evaluate(IndicatorSnapshot current, IndicatorSnapshot previous);
    }
}
