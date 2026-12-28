using DoWhatta.API.Product.Apps.Konnet.Features.Amenitiess.Mapper;
using DoWhatta.API.Product.Apps.Konnet.Features.Apartmentss.Mapper;
using DoWhatta.API.Product.Apps.Konnet.Features.Events.Mapper;
using DoWhatta.API.Product.Apps.Konnet.Features.FieldPartners.Mapper;
using DoWhatta.API.Product.Data;
using DoWhatta.API.Product.Guard;
using DoWhatta.API.Product.Mcp;
using Microsoft.AspNetCore.Mvc;
using DoWhatta.API.Product.Runtime.Store;
using DoWhatta.API.Product.Security;
using DoWhatta.API.Product.Security.Authorization;
using DoWhatta.API.Services;
using DoWhatta.Platform.Builder;
using DoWhatta.Platform.Core.Common;
using DoWhatta.Platform.Core.Runtime.Abstractions;
using DoWhatta.Platform.Core.Runtime.Settings;
using DoWhatta.Platform.Core.Settings;
using DoWhatta.Platform.Data.Extensions;
using DoWhatta.Platform.Infrastructure.HttpClients;
using DoWhatta.Platform.Infrastructure.Messaging.ServiceBus;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection.Extensions;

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
            RequiredSecrets.EnsurePresent(builder.Configuration,
                RequiredSecrets.PlatformDb, RequiredSecrets.ProductDb, RequiredSecrets.JwtSecret);
            builder.WebHost.AddServiceBus();

            builder.Services
                    .AddDoWhattaProductDatabase<DoWhattaProductDBContext>(builder.Configuration);
            builder.Services.AddPlatformServices(builder.Configuration);
            builder.Services.AddExternalServiceClient<InternalServiceSettings>(builder.Configuration);

            #region Runtime snapshot source

            // Runtime:SnapshotProvider selects where the runtime reads ApplicationContextSnapshots from:
            // "Database" = the ApplicationContextSnapshot table Studio publishes to; "File" (default) = Runtime:SnapshotFolder.
            var snapshotProvider = builder.Configuration.GetValue<string>($"{RuntimeSettings.SectionName}:SnapshotProvider");
            if (string.Equals(snapshotProvider, "Database", StringComparison.OrdinalIgnoreCase))
            {
                builder.Services.Replace(ServiceDescriptor.Singleton<IApplicationContextSnapshotStore, DatabaseApplicationContextSnapshotStore>());
            }

            #endregion

            #region Product Authorization (Runtime)

            // Override the platform policy provider with a product-aware provider
            builder.Services.AddSingleton<IAuthorizationPolicyProvider, ProductAuthorizationPolicyProvider>();

            builder.Services.AddScoped<IProductAuthorizationService, ProductAuthorizationService>();
            builder.Services.AddScoped<IProductContextResolver, ProductContextResolver>();
            builder.Services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();

            #endregion

            // Product (Konnet) specific implementation
            builder.Services.AddAutoMapper(cfg => { }, typeof(FieldPartnerMapper).Assembly);

           

            // Server-side re-check of every write: caller, tenant, role and the published field rules (see WriteGuardFilter).
            builder.Services.AddScoped<WriteGuardFilter>();
            builder.Services.AddScoped<ReadGuardFilter>();
            builder.Services.AddScoped<DoWhatta.API.Product.Services.FileStore>();
            builder.Services.AddScoped<DoWhatta.API.Product.Apps.Konnet.Features.Apartmentss.ApartmentPhotos>();
            builder.Services.AddScoped<DoWhatta.API.Product.Apps.Konnet.Features.Apartmentss.IApartmentChangeLog, DoWhatta.API.Product.Apps.Konnet.Features.Apartmentss.ApartmentChangeLog>();
            builder.Services.AddScoped<DoWhatta.API.Product.Apps.Konnet.Features.FieldPartners.PartnerPhotos>();
            builder.Services.Configure<MvcOptions>(o =>
            {
                o.Filters.AddService<WriteGuardFilter>(order: -100);
                o.Filters.AddService<ReadGuardFilter>(order: -100);
                o.Filters.Add<ProblemShapingFilter>();
            });

            // MCP endpoint for AI agents (off unless Mcp:Enabled; see docs/mcp.md).
            builder.Services.AddProductMcp(builder.Configuration);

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


            app.UseProductExceptionHandler();
            app.UseCors("AllowBlazorClient");
            app.ConfigureApplication();
            app.MapProductMcp();
            // yet to implement NotificationHub 

            app.Run();
        }
    }
}
 