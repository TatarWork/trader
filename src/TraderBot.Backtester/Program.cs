using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Globalization;
using TraderBot.Application;
using TraderBot.Application.Backtesting;
using TraderBot.Infrastructure;

var config = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: false)
    .AddEnvironmentVariables()
    .Build();

var services = new ServiceCollection();
services.AddLogging(b => b.AddSimpleConsole(o => o.SingleLine = true).SetMinimumLevel(LogLevel.Information));
services.AddApplication(config);
services.AddInfrastructure(config);

var provider = services.BuildServiceProvider();
var backtester = provider.GetRequiredService<IBacktester>();

var ticker = args.Length > 0 ? args[0] : "ROSN";
var from = args.Length > 1
    ? DateTime.Parse(args[1], CultureInfo.InvariantCulture,
        DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal)
    : DateTime.UtcNow.AddDays(-30);
var to = args.Length > 2
    ? DateTime.Parse(args[2], CultureInfo.InvariantCulture,
        DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal)
    : DateTime.UtcNow;

Console.WriteLine($"=== Backtest {ticker} {from:yyyy-MM-dd HH:mm:ss} UTC .. {to:yyyy-MM-dd HH:mm:ss} UTC ===");

var result = await backtester.RunAsync(ticker, from, to, new BacktestOptions());

Console.WriteLine();
Console.WriteLine("=== RESULT ===");
Console.WriteLine($"Ticker:          {result.Ticker}");
Console.WriteLine($"Period:          {result.From:yyyy-MM-dd HH:mm} UTC .. {result.To:yyyy-MM-dd HH:mm} UTC");
Console.WriteLine($"Initial deposit: {result.InitialDeposit:F2} ₽");
Console.WriteLine($"Final deposit:   {result.FinalDeposit:F2} ₽");
Console.WriteLine($"Net PnL:         {result.NetPnl:F2} ₽ ({result.NetPnlPercent:P2})");
Console.WriteLine($"Total trades:    {result.TotalTrades}");
Console.WriteLine($"Winning:         {result.WinningTrades}");
Console.WriteLine($"Losing:          {result.LosingTrades}");
Console.WriteLine($"Win rate:        {result.WinRate:P1}");
Console.WriteLine($"Profit factor:   {result.ProfitFactor:F2}");
Console.WriteLine($"Avg win:         {result.AvgWin:F2} ₽");
Console.WriteLine($"Avg loss:        {result.AvgLoss:F2} ₽");
Console.WriteLine($"Max drawdown:    {result.MaxDrawdownPercent:P2}");
Console.WriteLine();
Console.WriteLine("=== TRADES ===");
foreach (var t in result.Trades.Take(30))
{
    Console.WriteLine($"{t.EntryTime:yyyy-MM-dd HH:mm} UTC → {t.ExitTime:HH:mm} | {t.Phase,-12} | {t.Outcome,-6} | qty={t.Quantity,3} | entry={t.EntryPrice,8:F2} exit={t.ExitPrice,8:F2} | pnl={t.Pnl,8:F2} ₽ ({t.PnlPercent:P2})");
}
if (result.Trades.Count > 30) Console.WriteLine($"... and {result.Trades.Count - 30} more");
