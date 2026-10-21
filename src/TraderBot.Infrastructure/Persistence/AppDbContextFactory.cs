using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace TraderBot.Infrastructure.Persistence
{
    /// <summary>
    /// Design-time фабрика для EF Core. Используется только инструментами миграций
    /// (dotnet ef migrations add / database update), в рантайме не участвует.
    /// Позволяет EF создать AppDbContext, не полагаясь на DI из Program.cs.
    /// </summary>
    public sealed class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
    {
        public AppDbContext CreateDbContext(string[] args)
        {
            var config = new ConfigurationBuilder()
                .SetBasePath(Path.Combine(Directory.GetCurrentDirectory(), "..", "TraderBot.Web"))
                .AddJsonFile("appsettings.json", optional: true)
                .AddJsonFile("appsettings.Development.json", optional: true)
                .AddEnvironmentVariables()
                .Build();

            var conn = config.GetConnectionString("Default")
                ?? "Host=localhost;Port=5432;Database=traderbot;Username=postgres;Password=postgres;GSS Encryption Mode=Disable";

            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseNpgsql(conn)
                .Options;

            return new AppDbContext(options);
        }
    }
}
