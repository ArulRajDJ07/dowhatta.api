using Microsoft.AspNetCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DoWhatta.Platform.Infrastructure.HttpClients
{
    public static class ExternalServiceExtension
    {
        public static IServiceCollection AddExternalServiceClient<TServiceSetttings>(this IServiceCollection services, IConfiguration configuration) where TServiceSetttings : ExternalServiceSettings
        {
            services.Configure<TServiceSetttings>(configuration.GetSection($"AppSettings:{typeof(TServiceSetttings).Name}"));
            var serviceSettings = services.BuildServiceProvider().GetRequiredService<IOptions<TServiceSetttings>>().Value;

            if (serviceSettings == null && string.IsNullOrWhiteSpace(serviceSettings?.BaseUrl))
                throw new InvalidOperationException($"Missing Configuration in {typeof(TServiceSetttings).Name}");

            services.AddTransient<ExternalServiceHandler<TServiceSetttings>>();
            services.AddHttpClient<IExternalServiceClient<TServiceSetttings>, ExternalServiceClient<TServiceSetttings>>()
                    .AddHttpMessageHandler<ExternalServiceHandler<TServiceSetttings>>();

            return services;
        }
    }
}
