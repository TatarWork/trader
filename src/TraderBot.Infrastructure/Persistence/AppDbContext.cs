using Microsoft.EntityFrameworkCore;
using TraderBot.Infrastructure.Persistence.Entities;

namespace TraderBot.Infrastructure.Persistence
{
    public sealed class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<CandleEntity> Candles => Set<CandleEntity>();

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

            base.OnModelCreating(modelBuilder);
        }
    }
}
