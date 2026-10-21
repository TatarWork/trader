using System.Net.Sockets;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Serilog;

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

    // ───────────── HEALTH CHECKS ─────────────
    var connString = builder.Configuration.GetConnectionString("Default");
    var tinkoffEndpoint = builder.Configuration["Tinkoff:Endpoint"] ?? "invest-public-api.tinkoff.ru:443";

    var healthChecks = builder.Services.AddHealthChecks();

    if (!string.IsNullOrWhiteSpace(connString))
    {
        healthChecks.AddNpgSql(connString, name: "postgres", tags: new[] { "db" });
    }

    healthChecks.AddCheck("tinkoff-api", new TcpHealthCheck(tinkoffEndpoint), tags: new[] { "external" });

    // ───────────── PIPELINE ─────────────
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

    app.MapControllers();
    app.MapHealthChecks("/health");
    app.MapGet("/", () => Results.Ok(new { service = "TraderBot.Web", status = "running" }));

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

// ───────────── ВСПОМОГАТЕЛЬНЫЕ ТИПЫ ─────────────
public sealed class TinkoffOptions
{
    public const string SectionName = "Tinkoff";

    public string Token { get; init; } = "";
    public bool Sandbox { get; init; } = true;
    public string Endpoint { get; init; } = "invest-public-api.tinkoff.ru:443";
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
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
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