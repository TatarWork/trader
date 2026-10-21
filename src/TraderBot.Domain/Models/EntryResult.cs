namespace TraderBot.Domain.Models
{
    public sealed record EntryResult(bool Triggered, decimal EntryPrice, string? Reason);
}
