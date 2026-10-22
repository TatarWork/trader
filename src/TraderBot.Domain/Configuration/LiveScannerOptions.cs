using System.ComponentModel.DataAnnotations;

namespace TraderBot.Domain.Configuration;

public sealed record LiveScannerOptions
{
    public const string SectionName = "LiveScanner";

    [Range(1, 60)] public int ScanIntervalMinutes { get; init; } = 5;
    [Range(100, 1000)] public int LookbackBars { get; init; } = 200;
    [Range(1000, 10_000_000)] public decimal Deposit { get; init; } = 10_000m;
}