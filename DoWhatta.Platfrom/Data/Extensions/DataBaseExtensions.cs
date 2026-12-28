
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using DoWhatta.Platform.Data.Base;

namespace DoWhatta.Platform.Data.Extensions
{
    public static class DatabaseExtensions
    {
        /// <summary>
        /// SQL errors retried on top of EF's own transient list: -2 (client timeout while connecting or logging in, which
        /// is what a database that is waking up answers), 258 (wait timed out) and 10060 (connection attempt failed).
        /// </summary>
        private static readonly int[] TransientErrorsToAdd = [-2, 258, 10060];

        /// <summary>
        /// Lets the SQL client retry a failed connection attempt itself (idle-connection and login failures) and gives the
        /// login at least 30 seconds, so the first request after a start or a pause does not fail. Values the connection
        /// string already sets above these are kept. The string is never logged.
        /// </summary>
        public static string WithConnectRetry(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString)) return connectionString;
            try
            {
                var b = new SqlConnectionStringBuilder(connectionString);
                if (b.ConnectTimeout < 30) b.ConnectTimeout = 30;
                if (b.ConnectRetryCount < 3) b.ConnectRetryCount = 3;
                if (b.ConnectRetryInterval < 10) b.ConnectRetryInterval = 10;
                return b.ConnectionString;
            }
            catch (ArgumentException)
            {
                return connectionString;
            }
        }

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
                        WithConnectRetry(db.PlatformDBConnectionString),
                        sql =>
                        {
                            sql.CommandTimeout(db.CommandTimeoutSeconds);
                            sql.EnableRetryOnFailure(
                                db.RetryMaxAttempts,
                                db.RetryDelayDuration,
                                TransientErrorsToAdd);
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
                        WithConnectRetry(db.ProductDBConnectionString),
                        sql =>
                        {
                            sql.CommandTimeout(db.CommandTimeoutSeconds);
                            sql.EnableRetryOnFailure(
                                db.RetryMaxAttempts,
                                db.RetryDelayDuration,
                                TransientErrorsToAdd);
                        });
                }
            });

            return services;
        }
    }
}
