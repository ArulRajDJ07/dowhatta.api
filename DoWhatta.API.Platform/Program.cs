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
using DoWhatta.API.Mcp;
using DoWhatta.API.Security;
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
            RequiredSecrets.EnsurePresent(builder.Configuration,
                RequiredSecrets.PlatformDb, RequiredSecrets.ProductDb, RequiredSecrets.JwtSecret, RequiredSecrets.LicenseSigningKey);
            builder.WebHost.AddServiceBus();

            builder.Services
                    .AddDoWhattaPlatformDatabase<DoWhattaDBContext>(builder.Configuration);
            builder.Services.AddPlatformServices(builder.Configuration);
            builder.Services.AddExternalServiceClient<InternalServiceSettings>(builder.Configuration);
            builder.Services.AddAutoMapper(cfg => { }, typeof(UserMapper).Assembly);

            builder.Services.Configure<DoWhatta.API.Studio.Publishing.Validation.PublishSettings>(
                builder.Configuration.GetSection(DoWhatta.API.Studio.Publishing.Validation.PublishSettings.SectionName));

            // AI builder: drafts of metadata changes. Key from Key Vault secret "AiBuilder--ApiKey"; without it, drafts are written by hand only.
            builder.Services.Configure<DoWhatta.API.Studio.AiBuilder.AiBuilderSettings>(
                builder.Configuration.GetSection(DoWhatta.API.Studio.AiBuilder.AiBuilderSettings.SectionName));
            // AiBuilder:Provider "StandIn" swaps the model for a scripted conversation (never in Production), so Studio can be tried without a key.
            builder.Services.AddScoped<DoWhatta.API.Studio.AiBuilder.IAiDraftWriter>(sp =>
                string.Equals(sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<DoWhatta.API.Studio.AiBuilder.AiBuilderSettings>>().Value.Provider, "StandIn", StringComparison.OrdinalIgnoreCase)
                && !sp.GetRequiredService<IHostEnvironment>().IsProduction()
                    ? new DoWhatta.API.Studio.AiBuilder.ScriptedDraftWriter()
                    : ActivatorUtilities.CreateInstance<DoWhatta.API.Studio.AiBuilder.ClaudeDraftWriter>(sp));

            // Mobile OTP onboarding. Codes live in IDistributedCache: in-memory here; register Redis to share them across instances.
            builder.Services.Configure<DoWhatta.API.Features.Onboarding.OnboardingSettings>(
                builder.Configuration.GetSection(DoWhatta.API.Features.Onboarding.OnboardingSettings.SectionName));
            builder.Services.Configure<DoWhatta.API.Features.Onboarding.GoogleSignInSettings>(
                builder.Configuration.GetSection(DoWhatta.API.Features.Onboarding.GoogleSignInSettings.SectionName));
            builder.Services.AddDistributedMemoryCache();
            builder.Services.AddSingleton(TimeProvider.System);
            // SMS through Twilio when Twilio:AccountSid, Twilio:AuthToken (Key Vault "Twilio--AuthToken") and a sender are set;
            // otherwise codes are only logged, which keeps local runs working without Twilio.
            DoWhatta.API.Features.Onboarding.OtpSenderRegistration.AddOtpSender(builder.Services, builder.Configuration, builder.Environment.IsDevelopment());

            // MCP endpoint for AI agents: draft tools only (off unless Mcp:Enabled; see docs/mcp.md).
            builder.Services.AddPlatformMcp(builder.Configuration);

            // Studio is for builders: a token needs the StudioBuilder role (see Security/StudioBuilderPolicy.cs).
            builder.Services.AddStudioBuilderPolicy();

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
                // Set AppSettings:DowhattaDB:SkipMigrations=true (env AppSettings__DowhattaDB__SkipMigrations=true) to start without applying EF migrations.
                var skipMigrations = app.Configuration.GetValue<bool>("AppSettings:DowhattaDB:SkipMigrations");
                if (!skipMigrations && !platformDb.Database.IsSqlite())
                {
                    platformDb.Database.Migrate();
                }

            }


            app.UseCors("AllowBlazorClient");
            app.ConfigureApplication();
            app.MapPlatformMcp();
            // yet to implement NotificationHub 

            app.Run();
        }
    }
}
 