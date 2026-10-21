using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TraderBot.Application.Backtesting;
using TraderBot.Application.Indicators;
using TraderBot.Application.Risk.Implemetations;
using TraderBot.Application.Risk.Interfaces;
using TraderBot.Domain.Configuration;

namespace TraderBot.Application
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplication(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddOptions<RiskOptions>()
                .Bind(configuration.GetSection(RiskOptions.SectionName))
                .ValidateDataAnnotations()
                .ValidateOnStart();

            services.AddOptions<IndicatorSettings>()
                .Bind(configuration.GetSection(IndicatorSettings.SectionName))
                .ValidateDataAnnotations()
                .ValidateOnStart();

            // Риск
            services.AddTransient<IPositionSizer, PositionSizer>();
            services.AddSingleton<IRiskGuard, RiskGuard>();

            // Индикаторы
            services.AddTransient<IIndicatorCalculator, IndicatorCalculator>();
            services.AddTransient<ITrendFilter, TrendFilter>();
            services.AddTransient<ISetupZone, SetupZone>();
            services.AddTransient<IEntryTrigger, EntryTrigger>();

            // Бэктестер
            services.AddTransient<IBacktester, Backtester>();

            return services;
        }
    }
}
