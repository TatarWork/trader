using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TraderBot.Application.Abstractions;
using TraderBot.Infrastructure;

namespace TraderBot.Tests;

public class DependencyInjectionTests
{
    [Fact]
    public void AddInfrastructure_ResolvesTinkoffClient()
    {
        // Smoke-тест: DI собирается без сетевых вызовов.
        // ConnectionStrings:Default нужен, потому что AddInfrastructure проверяет
        // его наличие при регистрации DbContext. Реального подключения не будет —
        // DbContext создаётся лениво, а тест резолвит только Singleton ITinkoffClient.
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Tinkoff:Token"] = "t.test-token",
                ["Tinkoff:Sandbox"] = "true",
                ["Tinkoff:AppName"] = "TraderBot.Tests",
                ["ConnectionStrings:Default"] =
                    "Host=localhost;Port=5432;Database=traderbot;Username=postgres;Password=postgres;GSS Encryption Mode=Disable"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddInfrastructure(config);
        var provider = services.BuildServiceProvider();

        var client = provider.GetRequiredService<ITinkoffClient>();
        Assert.NotNull(client);
    }
}
