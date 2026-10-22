using TraderBot.Domain.Models;

namespace TraderBot.Application.Indicators;

public sealed record SetupZoneResult(bool InZone, string? Reason);

public interface ISetupZone
{
    SetupZoneResult Evaluate(IndicatorSnapshot currentMin30);
}
