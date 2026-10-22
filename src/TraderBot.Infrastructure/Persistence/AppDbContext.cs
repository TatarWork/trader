using Microsoft.EntityFrameworkCore;
using TraderBot.Domain.Models;
using TraderBot.Infrastructure.Persistence.Entities;

namespace TraderBot.Infrastructure.Persistence;

public sealed class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<CandleEntity> Candles => Set<CandleEntity>();
    public DbSet<SetupSignalRecord> SetupSignals => Set<SetupSignalRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var candle = modelBuilder.Entity<CandleEntity>();
        candle.ToTable("candles");
        candle.HasKey(x => x.Id);
        candle.Property(x => x.Ticker).HasMaxLength(32).IsRequired();
        candle.Property(x => x.Timeframe).HasConversion<string>().HasMaxLength(16).IsRequired();
        candle.Property(x => x.Open).HasPrecision(18, 6);
        candle.Property(x => x.High).HasPrecision(18, 6);
        candle.Property(x => x.Low).HasPrecision(18, 6);
        candle.Property(x => x.Close).HasPrecision(18, 6);
        candle.HasIndex(x => new { x.Ticker, x.Timeframe, x.Time })
              .IsUnique()
              .HasDatabaseName("ux_candles_ticker_tf_time");

        var signal = modelBuilder.Entity<SetupSignalRecord>();
        signal.ToTable("setup_signals");
        signal.HasKey(x => x.Id);
        signal.Property(x => x.Ticker).HasMaxLength(32).IsRequired();
        signal.Property(x => x.Direction).HasConversion<string>().HasMaxLength(8).IsRequired();
        signal.Property(x => x.Phase).HasConversion<string>().HasMaxLength(16).IsRequired();
        signal.Property(x => x.EntryPrice).HasPrecision(18, 6);
        signal.Property(x => x.StopPrice).HasPrecision(18, 6);
        signal.Property(x => x.TakePrice).HasPrecision(18, 6);
        signal.Property(x => x.Atr).HasPrecision(18, 6);
        signal.Property(x => x.RsiFast).HasPrecision(8, 2);
        signal.Property(x => x.Vwap).HasPrecision(18, 6);
        signal.Property(x => x.ExpectedProfit).HasPrecision(18, 2);
        signal.Property(x => x.MaxLoss).HasPrecision(18, 2);
        signal.Property(x => x.Status).HasMaxLength(16).IsRequired();
        signal.HasIndex(x => new { x.Ticker, x.SignalTime })
              .IsUnique()
              .HasDatabaseName("ux_signals_ticker_time");
        signal.HasIndex(x => x.CreatedAt).HasDatabaseName("ix_signals_created_at");

        base.OnModelCreating(modelBuilder);
    }
}