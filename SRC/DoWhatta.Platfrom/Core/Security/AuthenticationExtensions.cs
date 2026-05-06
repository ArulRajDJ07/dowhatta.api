using DoWhatta.Platform.Core.Authentication.JWT;
using DoWhatta.Platform.Core.Settings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Identity.Web;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DoWhatta.Platform.Core.Security
{
    public static class AuthenticationExtensions
    {
        public static IServiceCollection AddDowhattaAuthentication(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddSingleton<IAuthorizationPolicyProvider, AuthorizationPolicyProvider>();
            var serviceProvider = services.BuildServiceProvider();
            var authtype = serviceProvider.GetRequiredService<IOptions<ApplicationSettings>>().Value.AuthenticationMode;
            var defaultAuthenticationScheme = authtype.ToString();

            switch(authtype)
            {              
                case AuthenticationType.JwtBearer:

                    var jwtBearerSettings = serviceProvider.GetRequiredService<IOptions<JwtSettings>>().Value;
                    services.AddAuthentication(defaultAuthenticationScheme)
                         .AddJwtBearer(AuthenticationType.JwtBearer.ToString(), options =>
                         {
                             options.TokenValidationParameters = new TokenValidationParameters
                             {
                                 ValidateIssuer = true,
                                 ValidateAudience = true,
                                 ValidIssuer = jwtBearerSettings.Issuer,
                                 ValidAudience = jwtBearerSettings.Audience,
                                 IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtBearerSettings.SecretKey)),
                                 ValidateLifetime = true,
                                 ValidateIssuerSigningKey = true
                             };
                         });
                    break;
                case AuthenticationType.JwtBearerAzureAD:

                    services.AddAuthentication(defaultAuthenticationScheme)
                        .AddMicrosoftIdentityWebApi(configuration.GetSection(SecurityConstants.JwtBearerAzureADSettings), AuthenticationType.JwtBearerAzureAD.ToString());
                    break;
            }

            return services;
        }
    }
}
