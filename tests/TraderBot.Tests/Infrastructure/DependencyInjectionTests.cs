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
        // Smoke-тест: DI собирается без сетевых вызовов
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Tinkoff:Token"] = "t.test-token",
                ["Tinkoff:Sandbox"] = "true",
                ["Tinkoff:AppName"] = "TraderBot.Tests"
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
