using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Serilog;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DoWhatta.Platform.Core.Logging
{
    public static class LoggingServiceExtensions
    {
        public static IServiceCollection AddSeriLogService(this IServiceCollection services, IConfiguration configuration)
        {
            var loggerConfiguration = new LoggerConfiguration()
                .ReadFrom.Configuration(configuration) // Load configuration from appsettings.json or other sources
                .Enrich.FromLogContext()
                .WriteTo.Console(); // Add console sink (customize as needed)

            Log.Logger = loggerConfiguration.CreateLogger();
            return services.AddSingleton(Log.Logger);
        }
    }
}
