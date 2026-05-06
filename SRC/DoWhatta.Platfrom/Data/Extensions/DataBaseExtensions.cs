
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using DoWhatta.Platform.Data.Base;

namespace DoWhatta.Platform.Data.Extensions
{
    public static class DatabaseExtensions
    {
        public static IServiceCollection AddDoWhattaPlatformDatabase<TDbContext>(
            this IServiceCollection services,
            IConfiguration configuration)
            where TDbContext : ApplicationDbContext
        {
            services.Configure<DatabaseSettings>(
                configuration.GetSection("AppSettings:DowhattaDB"));

            services.AddDbContext<TDbContext>((sp, options) =>
            {
                var db = sp.GetRequiredService<IOptions<DatabaseSettings>>().Value;

                if (db.Provider.Equals("Sqlite", StringComparison.OrdinalIgnoreCase))
                {
                    options.UseSqlite($"Data Source={Path.Combine("SQL", "Dowhatta.db")}");
                }
                else
                {
                    options.UseSqlServer(
                        db.PlatformDBConnectionString,
                        sql =>
                        {
                            sql.CommandTimeout(db.CommandTimeoutSeconds);
                            sql.EnableRetryOnFailure(
                                db.RetryMaxAttempts,
                                db.RetryDelayDuration,
                                null);
                        });
                }
            });

            return services;
        }

        public static IServiceCollection AddDoWhattaProductDatabase<TDbContext>(
            this IServiceCollection services,
            IConfiguration configuration)
            where TDbContext : ApplicationDbContext
        {
            services.Configure<DatabaseSettings>(
                configuration.GetSection("AppSettings:DowhattaDB"));

            services.AddDbContext<TDbContext>((sp, options) =>
            {
                var db = sp.GetRequiredService<IOptions<DatabaseSettings>>().Value;

                if (db.Provider.Equals("Sqlite", StringComparison.OrdinalIgnoreCase))
                {
                    options.UseSqlite($"Data Source={Path.Combine("SQL", "DowhattaProduct.db")}");
                }
                else
                {
                    options.UseSqlServer(
                        db.ProductDBConnectionString,
                        sql =>
                        {
                            sql.CommandTimeout(db.CommandTimeoutSeconds);
                            sql.EnableRetryOnFailure(
                                db.RetryMaxAttempts,
                                db.RetryDelayDuration,
                                null);
                        });
                }
            });

            return services;
        }
    }
}
