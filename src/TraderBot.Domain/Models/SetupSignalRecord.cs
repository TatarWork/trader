using TraderBot.Domain.Enums;

namespace TraderBot.Domain.Models;

/// <summary>
/// Сохранённый сигнал в БД. Persisted-снапшот сетапа с уже рассчитанными
/// entry/stop/take/qty. POCO без EF-специфики — конфигурация в AppDbContext.
/// </summary>
public sealed class SetupSignalRecord
{
    public long Id { get; set; }
    public string Ticker { get; set; } = "";
    public DateTime SignalTime { get; set; }
    public TradeDirection Direction { get; set; }
    public TradePhase Phase { get; set; }
    public decimal EntryPrice { get; set; }
    public decimal StopPrice { get; set; }
    public decimal TakePrice { get; set; }
    public int Quantity { get; set; }
    public decimal Atr { get; set; }
    public decimal RsiFast { get; set; }
    public decimal Vwap { get; set; }
    public decimal ExpectedProfit { get; set; }
    public decimal MaxLoss { get; set; }

    /// <summary>New, Seen, Executed, Skipped</summary>
    public string Status { get; set; } = "New";
    public DateTime CreatedAt { get; set; }
}