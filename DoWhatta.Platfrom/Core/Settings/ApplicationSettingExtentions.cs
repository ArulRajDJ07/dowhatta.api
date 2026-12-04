using DoWhatta.Platform.Core.Security;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Azure.Extensions.AspNetCore.Configuration.Secrets;
using Azure.Identity;
using Azure.Security.KeyVault.Secrets;
using Microsoft.Extensions.DependencyInjection;
using Serilog;
using System;
using Microsoft.Extensions.Options;
using DoWhatta.Platform.Core.Logging;
using DoWhatta.Platform.Core.Authentication.ServiceKey;
using DoWhatta.Platform.Core.Authentication.JWT;

namespace DoWhatta.Platform.Core.Settings
{
    public static class ApplicationSettingExtensions
    {
        public static IWebHostBuilder AddApplicationConfiguration<T>(this IWebHostBuilder builder) where T : ApplicationSettings
        {
            return builder.ConfigureAppConfiguration((context, config) =>
            {
                var builtConfig = config.Build();

                // Add Azure Key Vault if endpoint is configured
                string keyVaultEndpoint = builtConfig["AzureKeyVaultEndPoints"];
                if (!string.IsNullOrWhiteSpace(keyVaultEndpoint))
                {
                    var secretClient = new SecretClient(new Uri(keyVaultEndpoint), new Azure.Identity.DefaultAzureCredential());
                    config.AddAzureKeyVault(secretClient, new KeyVaultSecretManager());
                }

                // Configure Azure App Configuration
                ConfigureAzureAppConfiguration(builtConfig, config, builder);
            })
            .ConfigureServices((context, services) =>
            {
                var config = context.Configuration;

                // Register application settings
                services.Configure<ApplicationSettings>(config.GetSection(SecurityConstants.AppSettings));
                services.Configure<T>(config.GetSection(SecurityConstants.AppSettings));
                services.AddSeriLogService(config);

                // Register singleton settings
                services.AddSingleton<T>(ctx => ctx.GetRequiredService<IOptions<T>>().Value);

                // Register authentication settings based on mode
                var serviceProvider = services.BuildServiceProvider();
                var appSettings = serviceProvider.GetRequiredService<T>();

                RegisterAuthenticationSettings(services, config, appSettings.AuthenticationMode);
            });
        }

        private static void ConfigureAzureAppConfiguration(IConfigurationRoot builtConfig, IConfigurationBuilder config, IWebHostBuilder builder)
        {
            var appConfigurationSection = builtConfig.GetSection("AppSetting:ApplicationConfiguration");

            string connectionString = appConfigurationSection["ConnectionString"];
            string refreshIntervalStr = appConfigurationSection["RefreshInterval"];

            if (!string.IsNullOrWhiteSpace(connectionString) &&
                int.TryParse(refreshIntervalStr, out int refreshInterval) && refreshInterval > 0)
            {
                builder.ConfigureServices(services => services.AddAzureAppConfiguration());

                config.AddAzureAppConfiguration(options =>
                {
                    options.Connect(connectionString);
                    options.ConfigureRefresh(refresh =>
                    {
                        refresh.Register(AppConfigurationConstant.SentinelKey, true)
                               .SetCacheExpiration(TimeSpan.FromSeconds(refreshInterval));
                    });
                });
            }
        }

        private static void RegisterAuthenticationSettings(IServiceCollection services, IConfiguration config, AuthenticationType authenticationMode)
        {
            switch (authenticationMode)
            {
                case AuthenticationType.ApiServiceKey:
                    services.Configure<ServiceKeySettings>(config.GetSection("AppSettings:ServiceKeySettings"));
                    break;

                case AuthenticationType.JwtBearer:
                    services.Configure<JwtSettings>(config.GetSection("AppSettings:JwtSettings"));
                    break;

                case AuthenticationType.JwtBearerAzureAD:
                    // Future implementation placeholder
                    break;
            }
        }
    }
}
