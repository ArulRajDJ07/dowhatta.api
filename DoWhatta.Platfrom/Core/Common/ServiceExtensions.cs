using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.Json.Serialization;
using DoWhatta.Platform.Core.Behaviour;
using DoWhatta.Platform.Core.DependencyInjection;
using DoWhatta.Platform.Core.Exceptions;
using DoWhatta.Platform.Core.Security;
using DoWhatta.Platform.Core.Settings;
using DoWhatta.Platform.Core.Runtime.Settings;
using Microsoft.Identity.Web.Internal;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Hosting;

namespace DoWhatta.Platform.Core.Common
{
    public static class PlatformServiceRegistration
    {
        public static IServiceCollection AddPlatformServices(this IServiceCollection services, IConfiguration configuration)
        {
            var assembly = Assembly.GetCallingAssembly();

            services.Configure<RuntimeSettings>(configuration.GetSection(RuntimeSettings.SectionName));

            services.AddContextAccessors();

            services.AddDependencyInjectionServices();
            services.AddControllersWithJson();
            services.AddAuthenticationServices(configuration);
            services.AddMediatRServices(assembly);
           
            services.AddSwaggerDocumentation();
           

            return services;
        }

        private static IServiceCollection AddControllersWithJson(this IServiceCollection services)
        {
            services.AddControllers(options => options.Filters.Add<NotFoundExceptionFilter>()).AddJsonOptions(options =>
            {
                options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
            });

            services.AddRouting(options => options.LowercaseUrls = true);
            return services;
        }

        private static IServiceCollection AddAuthenticationServices(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddDowhattaAuthentication(configuration);
            return services;
        }

        private static IServiceCollection AddMediatRServices(this IServiceCollection services, Assembly assembly)
        {
            services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationPipelineBehavior<,>));
            services.AddValidatorsFromAssemblies(new List<Assembly> { assembly });
            services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(assembly));
            
            return services;
        }

        private static IServiceCollection AddSwaggerDocumentation(this IServiceCollection services)
        {
            services.AddSwaggerGen(options =>
            {
                options.AddSecurityDefinitions();
            });

            return services;
        }

        private static void AddSecurityDefinitions(this SwaggerGenOptions options)
        {
            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                In = ParameterLocation.Header,
                Description = "Please enter a valid token",
                Name = "Authorization",
                Type = SecuritySchemeType.Http,
                BearerFormat = "JWT",
                Scheme = "Bearer"
            });

            options.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference
                        {
                            Type = ReferenceType.SecurityScheme,
                            Id = "Bearer"
                        }
                    },
                    Array.Empty<string>()
                }
            });
        }

        private static IServiceCollection AddContextAccessors(this IServiceCollection services)
        {
            services.AddHttpContextAccessor();

            services.AddKeyedTransient<IUserContextProvider, UserContextProvider>(UserContextType.SignedInUser);

            services.AddTransient<IUserContextProvider>(serviceProvider =>
                serviceProvider.GetRequiredKeyedService<IUserContextProvider>(UserContextType.SignedInUser)
            );

            return services;
        }

        public  static WebApplication ConfigureApplication(this WebApplication app)
        {
            // Swagger UI at /swagger, OpenAPI JSON at /swagger/v1/swagger.json.
            // Switch with "Swagger:Enabled" (env Swagger__Enabled). Default: on except in Production.
            var swaggerEnabled = app.Configuration.GetValue<bool?>("Swagger:Enabled") ?? !app.Environment.IsProduction();
            if (swaggerEnabled)
            {
                app.UseSwagger();
                app.UseSwaggerUI();
                app.UseWhen(web => web.Request.Path.StartsWithSegments("/swagger"), appbuilder => appbuilder.UseMiddleware<HttpRequestLogger>());
            }

            var appConfigurationSection = app.Configuration.GetSection("AppSettings:AppConfigurations");
            if (!string.IsNullOrWhiteSpace(appConfigurationSection["ConnectionString"]))
                app.UseAzureAppConfiguration();
            //app.UseMiddleware<GlobalExceptionMiddleware>();
            app.UseHttpsRedirection();
            app.UseRouting();
            app.UseAuthentication();
            app.UseAuthorization();
            app.UseEndpoints(endpoints => { endpoints.MapControllers(); });

            return app;
        }
    }
}
