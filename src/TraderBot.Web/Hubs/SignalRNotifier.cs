using Microsoft.AspNetCore.SignalR;
using TraderBot.Application.Abstractions;
using TraderBot.Domain.Models;

namespace TraderBot.Web.Hubs;

/// <summary>
/// Реализация ISignalNotifier через SignalR. Singleton — IHubContext thread-safe.
/// Шлёт событие "NewSignal" всем подключённым + в группу тикера.
/// </summary>
public sealed class SignalRNotifier : ISignalNotifier
{
    private readonly IHubContext<SignalHub> _hub;
    private readonly ILogger<SignalRNotifier> _logger;

    public SignalRNotifier(IHubContext<SignalHub> hub, ILogger<SignalRNotifier> logger)
    {
        _hub = hub;
        _logger = logger;
    }

    public async Task NotifySignalAsync(SetupSignalRecord signal, CancellationToken ct = default)
    {
        var payload = new
        {
            id = signal.Id,
            ticker = signal.Ticker,
            signalTime = signal.SignalTime.ToString("yyyy-MM-dd HH:mm:ss"),
            direction = signal.Direction.ToString(),
            phase = signal.Phase.ToString(),
            entryPrice = signal.EntryPrice,
            stopPrice = signal.StopPrice,
            takePrice = signal.TakePrice,
            quantity = signal.Quantity,
            rsiFast = signal.RsiFast,
            atr = signal.Atr,
            vwap = signal.Vwap,
            expectedProfit = signal.ExpectedProfit,
            maxLoss = signal.MaxLoss,
            status = signal.Status,
            createdAt = signal.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss")
        };

        try
        {
            await _hub.Clients.All.SendAsync("NewSignal", payload, ct);
            await _hub.Clients.Group(signal.Ticker).SendAsync("NewSignal", payload, ct);

            _logger.LogInformation("📡 SignalR push: {Ticker} {Time}", signal.Ticker, signal.SignalTime);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "SignalR push failed for {Ticker}", signal.Ticker);
        }
    }
}
