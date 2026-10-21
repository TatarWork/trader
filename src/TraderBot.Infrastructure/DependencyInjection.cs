using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TraderBot.Application.Abstractions;
using TraderBot.Domain.Configuration;
using TraderBot.Infrastructure.Collectors;
using TraderBot.Infrastructure.Persistence;
using TraderBot.Infrastructure.Tinkoff;

namespace TraderBot.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
        {
            services
                .AddOptions<TinkoffOptions>()
                .Bind(configuration.GetSection(TinkoffOptions.SectionName))
                .ValidateDataAnnotations()
                .ValidateOnStart();

            services
                .AddOptions<DataCollectorOptions>()
                .Bind(configuration.GetSection(DataCollectorOptions.SectionName))
                .ValidateDataAnnotations()
                .ValidateOnStart();

            services.AddSingleton<ITinkoffClient, TinkoffClient>();

            var conn = configuration.GetConnectionString("Default");
            if (string.IsNullOrWhiteSpace(conn))
                throw new InvalidOperationException("ConnectionStrings:Default is required.");

            services.AddDbContext<AppDbContext>(opt => opt.UseNpgsql(conn));

            services.AddScoped<ICandleStore, CandleStore>();
            services.AddScoped<CandleStore>();  // оба, чтобы DataCollector работал с конкретным типом

            services.AddHostedService<DataCollector>();

            return services;
        }
    }
}
