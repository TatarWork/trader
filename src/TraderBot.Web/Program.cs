using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using Serilog;
using System.Net.Sockets;
using TraderBot.Application;
using TraderBot.Application.Abstractions;
using TraderBot.Domain.Configuration;
using TraderBot.Infrastructure;
using TraderBot.Web.Hubs;

// ───────────── BOOTSTRAP LOGGER (видим ошибки старта) ─────────────
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    Log.Information("Starting TraderBot.Web");

    var builder = WebApplication.CreateBuilder(args);

    // Serilog как провайдер логирования
    builder.Host.UseSerilog((ctx, services, cfg) => cfg
        .ReadFrom.Configuration(ctx.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext()
        .WriteTo.Console());

    // ───────────── OPTIONS С ВАЛИДАЦИЕЙ ─────────────
    builder.Services
        .AddOptions<TinkoffOptions>()
        .Bind(builder.Configuration.GetSection(TinkoffOptions.SectionName))
        .ValidateDataAnnotations()
        .ValidateOnStart();

    builder.Services.AddApplication(builder.Configuration);
    builder.Services.AddInfrastructure(builder.Configuration);

    builder.Services.AddSignalR();
    builder.Services.AddSingleton<TraderBot.Application.Abstractions.ISignalNotifier, SignalRNotifier>();

    // Health checks
    var connString = builder.Configuration.GetConnectionString("Default");
    var tinkoffEndpoint = builder.Configuration["Tinkoff:Endpoint"] ?? "invest-public-api.tinkoff.ru:443";

    var healthChecks = builder.Services.AddHealthChecks();
    if (!string.IsNullOrWhiteSpace(connString))
        healthChecks.AddNpgSql(connString, name: "postgres", tags: new[] { "db" });

    healthChecks.AddCheck("tinkoff-api", new TcpHealthCheck(tinkoffEndpoint), tags: new[] { "external" });

    builder.Services.AddControllers();
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen();

    var app = builder.Build();

    app.Logger.LogInformation("Environment: {Env}", app.Environment.EnvironmentName);
    app.Logger.LogInformation("Postgres configured: {HasConn}", !string.IsNullOrWhiteSpace(connString));
    app.Logger.LogInformation("Tinkoff endpoint: {Endpoint}", tinkoffEndpoint);

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
    }

    using (var scope = app.Services.CreateScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<TraderBot.Infrastructure.Persistence.AppDbContext>();
        await db.Database.MigrateAsync();
        app.Logger.LogInformation("DB migrations applied");
    }

    app.MapControllers();

    app.UseStaticFiles();
    app.MapHub<SignalHub>("/hub/signals");

    app.MapHealthChecks("/health");
    app.MapGet("/", () => Results.Ok(new { service = "TraderBot.Web", status = "running" }));

    if (app.Environment.IsDevelopment())
    {
        app.MapGet("/debug/tinkoff/{ticker}", async (
            string ticker,
            ITinkoffClient client,
            CancellationToken ct) =>
        {
            var uid = await client.GetInstrumentUidAsync(ticker, ct);
            var price = await client.GetLastPriceAsync(ticker, ct);
            return Results.Ok(new { ticker, uid, price });
        });

        app.MapGet("/debug/db/summary", async (
            TraderBot.Infrastructure.Persistence.CandleStore store,
            CancellationToken ct) =>
        {
            var summary = await store.GetSummaryAsync(ct);
            return Results.Ok(summary.Select(s => new
            {
                ticker = s.Ticker,
                timeframe = s.Timeframe.ToString(),
                count = s.Count,
                lastTime = s.LastTime
            }));
        });

        app.MapGet("/debug/signals/recent", async (
        TraderBot.Application.Abstractions.ISignalRepository repo,
        int limit = 50,
        CancellationToken ct = default) =>
        {
            var signals = await repo.GetRecentAsync(limit, ct);
            return Results.Ok(signals.Select(s => new
            {
                s.Id,
                s.Ticker,
                SignalTime = s.SignalTime.ToString("yyyy-MM-dd HH:mm"),
                Direction = s.Direction.ToString(),
                s.EntryPrice,
                s.StopPrice,
                s.TakePrice,
                s.Quantity,
                s.RsiFast,
                s.Atr,
                s.Vwap,
                s.ExpectedProfit,
                s.MaxLoss,
                s.Status
            }));
        });

        app.MapPost("/debug/signals/fake", async (
            TraderBot.Application.Abstractions.ISignalRepository repo,
            TraderBot.Application.Abstractions.ISignalNotifier notifier,
            CancellationToken ct) =>
        {
            var signal = new TraderBot.Domain.Models.SetupSignalRecord
            {
                Ticker = "TEST",
                SignalTime = DateTime.UtcNow,
                Direction = TraderBot.Domain.Enums.TradeDirection.Long,
                Phase = TraderBot.Domain.Enums.TradePhase.Continuation,
                EntryPrice = 380.00m,
                StopPrice = 378.10m,
                TakePrice = 385.70m,
                Quantity = 50,
                Atr = 1.27m,
                RsiFast = 8.5m,
                Vwap = 381.20m,
                ExpectedProfit = 285.00m,
                MaxLoss = 95.00m,
                Status = "New",
                CreatedAt = DateTime.UtcNow
            };

            var saved = await repo.TrySaveAsync(signal, ct);
            if (saved)
                await notifier.NotifySignalAsync(signal, ct);

            return Results.Ok(new
            {
                status = saved ? "fake signal saved and pushed" : "duplicate (already exists)",
                ticker = signal.Ticker,
                time = signal.SignalTime.ToString("yyyy-MM-dd HH:mm:ss"),
                id = signal.Id
            });
        });

        app.MapPost("/debug/signals/scan", async (
            TraderBot.Infrastructure.Scanners.ScannerService scanner,
            CancellationToken ct) =>
        {
            await scanner.ScanNowAsync(ct);
            return Results.Ok(new { status = "scan triggered" });
        });
    }

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "TraderBot.Web terminated unexpectedly");
    throw;
}
finally
{
    Log.CloseAndFlush();
}

/// Проверяет TCP-соединение с Tinkoff API (без авторизации).
public sealed class TcpHealthCheck : IHealthCheck
{
    private readonly string _host;
    private readonly int _port;

    public TcpHealthCheck(string endpoint)
    {
        var parts = endpoint.Split(':');
        _host = parts[0];
        _port = parts.Length > 1 && int.TryParse(parts[1], out var p) ? p : 443;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            using var client = new TcpClient();
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(TimeSpan.FromSeconds(3));
            await client.ConnectAsync(_host, _port, cts.Token);
            return HealthCheckResult.Healthy($"TCP {_host}:{_port} reachable");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy($"Cannot reach {_host}:{_port}", ex);
        }
    }
}
