namespace TraderBot.Domain.Models;

public sealed record IndicatorSnapshot(
    DateTime Time,
    decimal Close,
    decimal? Rsi = null,
    decimal? Macd = null,
    decimal? MacdSignal = null,
    decimal? MacdHistogram = null,
    decimal? EmaFast = null,
    decimal? EmaSlow = null,
    decimal? RsiFast = null,
    decimal? BbUpper = null,
    decimal? BbMiddle = null,
    decimal? BbLower = null,
    decimal? Atr = null,
    decimal? Vwap = null);
