using DoWhatta.Platform.Core.Settings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using System;
using System.Threading.Tasks;

namespace DoWhatta.Platform.Core.Security
{
    public class AuthorizationPolicyProvider(IOptions<ApplicationSettings> options, IOptions<AuthorizationOptions> authorizationOptions) : IAuthorizationPolicyProvider
    {
        private readonly AuthenticationType _authenticationMode = options.Value.AuthenticationMode;
        // Policies registered with AddAuthorization / AddAuthorizationBuilder (for example "StudioBuilder") live in AuthorizationOptions.
        // This provider replaces the default one, so without this fallback it never finds them and every endpoint that names one answers 500.
        private readonly DefaultAuthorizationPolicyProvider _registered = new(authorizationOptions);

        public Task<AuthorizationPolicy> GetDefaultPolicyAsync()
        {
            return Task.FromResult(CreateAuthorizationPolicy(_authenticationMode));
        }

        public Task<AuthorizationPolicy?> GetFallbackPolicyAsync()
        {
            return Task.FromResult<AuthorizationPolicy?>(null);
        }

        public Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
        {
            if (Enum.TryParse(policyName, true, out AuthenticationType authenticationType))
            {
                return Task.FromResult<AuthorizationPolicy?>(CreateAuthorizationPolicy(authenticationType));
            }

            return _registered.GetPolicyAsync(policyName);
        }

        private AuthorizationPolicy CreateAuthorizationPolicy(AuthenticationType authenticationType)
        {
            return new AuthorizationPolicyBuilder(authenticationType.ToString())
                .RequireAuthenticatedUser()
                .Build();
        }
    }
}
