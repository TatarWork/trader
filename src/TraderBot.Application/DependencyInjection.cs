using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TraderBot.Application.Risk.Implemetations;
using TraderBot.Application.Risk.Interfaces;
using TraderBot.Domain.Configuration;

namespace TraderBot.Application
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplication(this IServiceCollection services, IConfiguration configuration)
        {
            // Risk options — привязка + валидация [Range] на старте
            services
                .AddOptions<RiskOptions>()
                .Bind(configuration.GetSection(RiskOptions.SectionName))
                .ValidateDataAnnotations()
                .ValidateOnStart();

            // Indicator settings — для будущего радара
            services
                .AddOptions<IndicatorSettings>()
                .Bind(configuration.GetSection(IndicatorSettings.SectionName))
                .ValidateDataAnnotations()
                .ValidateOnStart();

            // Stateless — новый экземпляр на каждый вызов
            services.AddTransient<IPositionSizer, PositionSizer>();

            // Stateful — один на приложение, сбрасывается в полночь
            services.AddSingleton<IRiskGuard, RiskGuard>();

            return services;
        }
    }
}
