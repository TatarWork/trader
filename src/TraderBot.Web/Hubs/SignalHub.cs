using Microsoft.AspNetCore.SignalR;

namespace TraderBot.Web.Hubs;

/// <summary>
/// SignalR hub для push сигналов фронту. Клиент может подписаться на все сигналы
/// (по умолчанию) или на конкретный тикер (группа).
/// Методы:
///   - Subscribe(ticker)   — подписаться на группу тикера
///   - Unsubscribe(ticker) — отписаться
/// Сервер шлёт события:
///   - "NewSignal" — при появлении нового сигнала
/// </summary>
public sealed class SignalHub : Hub
{
    public async Task Subscribe(string ticker)
    {
        if (string.IsNullOrWhiteSpace(ticker)) return;
        await Groups.AddToGroupAsync(Context.ConnectionId, ticker.ToUpperInvariant());
    }

    public async Task Unsubscribe(string ticker)
    {
        if (string.IsNullOrWhiteSpace(ticker)) return;
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, ticker.ToUpperInvariant());
    }

    public override async Task OnConnectedAsync()
    {
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        await base.OnDisconnectedAsync(exception);
    }
}