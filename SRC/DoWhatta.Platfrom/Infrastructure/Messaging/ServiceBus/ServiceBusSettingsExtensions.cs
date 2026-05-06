using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Azure.Messaging.ServiceBus;

namespace DoWhatta.Platform.Infrastructure.Messaging.ServiceBus
{
    public static class ServiceBusExtensions
    {
        private const string ServiceBusSettingsSection = "AppSettings:ServiceBusSettings";

        public static IWebHostBuilder AddServiceBus(this IWebHostBuilder builder)
        {
            return builder.ConfigureServices((context, services) =>
            {
                var configuration = context.Configuration;

                // Bind ServiceBusSettings from configuration
                services.Configure<ServiceBusSettings>(configuration.GetSection(ServiceBusSettingsSection));

                // Register ServiceBusSettings as a singleton
                services.AddSingleton(sp => sp.GetRequiredService<IOptions<ServiceBusSettings>>().Value);

                // Register ServiceBusClient using resolved settings
                services.AddSingleton(sp =>
                {
                    var settings = sp.GetRequiredService<ServiceBusSettings>();
                    return new ServiceBusClient(settings.ConnectionString, new ServiceBusClientOptions
                    {
                        TransportType = ServiceBusTransportType.AmqpWebSockets
                    });
                });
                // Register DoWhattaServiceBusClient
                services.AddSingleton<IDoWhattaServiceBusClient, DoWhattaServiceBusClient>();
            });
        }
    }
}
