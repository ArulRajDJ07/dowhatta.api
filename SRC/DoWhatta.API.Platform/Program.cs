using DoWhatta.API.Data;
using DoWhatta.API.Features.FeaturePages.Mapper;
using DoWhatta.API.Features.FieldControls.Mapper;
using DoWhatta.API.Features.LicenseManagement.Security;
using DoWhatta.API.Features.MetaModel.Mapper;
using DoWhatta.API.Features.Organizations.Mapper;
using DoWhatta.API.Features.PageFields.Mapper;
using DoWhatta.API.Features.PageSections.Mapper;
using DoWhatta.API.Features.ProductFeatures.Mapper;
using DoWhatta.API.Features.ProductNavigations.Mapper;
using DoWhatta.API.Features.Products.Mapper;
using DoWhatta.API.Features.User.Mapper;
using DoWhatta.API.Features.Webhookss.Mapper;
using DoWhatta.API.Services;
using DoWhatta.Platform.Builder;
using DoWhatta.Platform.Builder.Output;
using DoWhatta.Platform.Builder.Output.Writers;
using DoWhatta.Platform.Core.Common;
using DoWhatta.Platform.Core.Settings;
using DoWhatta.Platform.Data.Extensions;
using DoWhatta.Platform.Infrastructure.HttpClients;
using DoWhatta.Platform.Infrastructure.Messaging.ServiceBus;
using Microsoft.EntityFrameworkCore;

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
                    .AddDoWhattaPlatformDatabase<DoWhattaDBContext>(builder.Configuration);
            builder.Services.AddPlatformServices(builder.Configuration);
            builder.Services.AddExternalServiceClient<InternalServiceSettings>(builder.Configuration);
            builder.Services.AddAutoMapper(typeof(UserMapper));
            builder.Services.AddAutoMapper(typeof(MetaModelMapper));
            builder.Services.AddAutoMapper(typeof(EntityPropertyMetaModelMapper));
            builder.Services.AddAutoMapper(typeof(OrganizationMapper));
            builder.Services.AddAutoMapper(typeof(ProductMapper));            
            builder.Services.AddAutoMapper(typeof(ProductFeatureMapper));
            builder.Services.AddAutoMapper(typeof(FeaturePageMapper));
            builder.Services.AddAutoMapper(typeof(PageSectionMapper));
            builder.Services.AddAutoMapper(typeof(PageFieldMapper));
            builder.Services.AddAutoMapper(typeof(FieldControlMapper));
            builder.Services.AddAutoMapper(typeof(WebhooksMapper));

            builder.Services.AddScoped<DoWhattaCodeGenerator>();

            // Register License Security Service for cryptographic operations
            builder.Services.AddSingleton<LicenseSecurityService>();

            // Code Generation Output Writers (Local default, Git optional)
            builder.Services.AddScoped<ICodeOutputWriter, LocalFileSystemWriter>();

            var gitOptions = new AzureDevOpsGitWriterOptions();
            builder.Configuration.GetSection("CodeGen:AzureDevOpsGit").Bind(gitOptions);
            builder.Services.AddSingleton(gitOptions);
            builder.Services.AddHttpClient<AzureDevOpsGitWriter>();
            builder.Services.AddScoped<ICodeOutputWriter>(sp =>
            {
                var http = sp.GetRequiredService<AzureDevOpsGitWriter>();
                return http;
            });

            builder.Services.AddScoped<CodeOutputOrchestrator>();
            // Yet to Implement Signar 
            // Yet to Implement Caching 
            // Yet to implement Background Job

            var app = builder.Build();
           
            using (var scope = app.Services.CreateScope())
            {
                var platformDb = scope.ServiceProvider.GetRequiredService<DoWhattaDBContext>();
                if (!platformDb.Database.IsSqlite())
                {
                    platformDb.Database.Migrate();
                }

            }


            app.UseCors("AllowBlazorClient");
            app.ConfigureApplication();
            // yet to implement NotificationHub 

            app.Run();
        }
    }
}
 