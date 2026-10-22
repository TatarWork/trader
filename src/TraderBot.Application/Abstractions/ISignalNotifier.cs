using TraderBot.Domain.Models;

namespace TraderBot.Application.Abstractions;

public interface ISignalNotifier
{
    Task NotifySignalAsync(SetupSignalRecord signal, CancellationToken ct = default);
}