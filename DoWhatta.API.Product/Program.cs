using DoWhatta.API.Product.Apps.Konnet.Features.Amenitiess.Mapper;
using DoWhatta.API.Product.Apps.Konnet.Features.Apartmentss.Mapper;
using DoWhatta.API.Product.Apps.Konnet.Features.Events.Mapper;
using DoWhatta.API.Product.Apps.Konnet.Features.FieldPartners.Mapper;
using DoWhatta.API.Product.Data;
using DoWhatta.API.Product.Security;
using DoWhatta.API.Product.Security.Authorization;
using DoWhatta.API.Services;
using DoWhatta.Platform.Builder;
using DoWhatta.Platform.Core.Common;
using DoWhatta.Platform.Core.Settings;
using DoWhatta.Platform.Data.Extensions;
using DoWhatta.Platform.Infrastructure.HttpClients;
using DoWhatta.Platform.Infrastructure.Messaging.ServiceBus;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;

namespace DoWhatta.API
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);
           
            // Add CORS policy
            builder.Services.AddCors(options =>
            {
                options.AddPolicy("AllowBlazorClient",
                    policy =>
                    {
                        policy
                             .WithOrigins(
                                 "https://localhost:7092",                 // Local Blazor
                                 "http://localhost:7092",
                                 "https://dowhatta.azurewebsites.net"      // Azure Blazor App
                             )
                             .AllowAnyHeader()
                             .AllowAnyMethod()
                             .AllowCredentials(); // only if using auth cookies / tokens
                    });
            });

            builder.WebHost.AddApplicationConfiguration<ApplicationSettings>();
            builder.WebHost.AddServiceBus();

            builder.Services
                    .AddDoWhattaProductDatabase<DoWhattaProductDBContext>(builder.Configuration);
            builder.Services.AddPlatformServices(builder.Configuration);
            builder.Services.AddExternalServiceClient<InternalServiceSettings>(builder.Configuration);

            #region Product Authorization (Runtime)

            // Override the platform policy provider with a product-aware provider
            builder.Services.AddSingleton<IAuthorizationPolicyProvider, ProductAuthorizationPolicyProvider>();

            builder.Services.AddScoped<IProductAuthorizationService, ProductAuthorizationService>();
            builder.Services.AddScoped<IProductContextResolver, ProductContextResolver>();
            builder.Services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();

            #endregion

            // Product (Konnet) specific implementation
            builder.Services.AddAutoMapper(cfg => { }, typeof(FieldPartnerMapper).Assembly);

           

            builder.Services.AddScoped<DoWhattaCodeGenerator>();
            // Yet to Implement Signar 
            // Yet to Implement Caching 
            // Yet to implement Background Job

            var app = builder.Build();
           
            using (var scope = app.Services.CreateScope())
            {
                var productDb = scope.ServiceProvider.GetRequiredService<DoWhattaProductDBContext>();
                // Set AppSettings:DowhattaDB:SkipMigrations=true (env AppSettings__DowhattaDB__SkipMigrations=true) to start without applying EF migrations.
                var skipMigrations = app.Configuration.GetValue<bool>("AppSettings:DowhattaDB:SkipMigrations");
                if (!skipMigrations && !productDb.Database.IsSqlite())
                {
                    productDb.Database.Migrate();
                }
            }


            app.UseCors("AllowBlazorClient");
            app.ConfigureApplication();
            // yet to implement NotificationHub 

            app.Run();
        }
    }
}
 