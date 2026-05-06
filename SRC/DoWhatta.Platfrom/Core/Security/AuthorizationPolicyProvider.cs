using DoWhatta.Platform.Core.Settings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using System;
using System.Threading.Tasks;

namespace DoWhatta.Platform.Core.Security
{
    public class AuthorizationPolicyProvider(IOptions<ApplicationSettings> options) : IAuthorizationPolicyProvider
    {
        private readonly AuthenticationType _authenticationMode = options.Value.AuthenticationMode;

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

            return Task.FromResult<AuthorizationPolicy?>(null);
        }

        private AuthorizationPolicy CreateAuthorizationPolicy(AuthenticationType authenticationType)
        {
            return new AuthorizationPolicyBuilder(authenticationType.ToString())
                .RequireAuthenticatedUser()
                .Build();
        }
    }
}
