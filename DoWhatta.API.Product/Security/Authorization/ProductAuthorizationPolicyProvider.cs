using DoWhatta.Platform.Core.Security;
using DoWhatta.Platform.Core.Settings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using System;
using System.Threading.Tasks;

namespace DoWhatta.API.Product.Security.Authorization
{
    public class ProductAuthorizationPolicyProvider(IOptions<ApplicationSettings> options) : IAuthorizationPolicyProvider
    {
        private readonly AuthenticationType _authenticationMode = options.Value.AuthenticationMode;

        public Task<AuthorizationPolicy> GetDefaultPolicyAsync()
        {
            return Task.FromResult(new AuthorizationPolicyBuilder(_authenticationMode.ToString())
                .RequireAuthenticatedUser()
                .Build());
        }

        public Task<AuthorizationPolicy?> GetFallbackPolicyAsync() => Task.FromResult<AuthorizationPolicy?>(null);

        public Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
        {
            #region Auth Scheme Policies (existing behavior)

            if (Enum.TryParse(policyName, true, out AuthenticationType authenticationType))
            {
                var schemePolicy = new AuthorizationPolicyBuilder(authenticationType.ToString())
                    .RequireAuthenticatedUser()
                    .Build();

                return Task.FromResult<AuthorizationPolicy?>(schemePolicy);
            }

            #endregion

            #region Permission Policies

            // Supported formats:
            // 1) "PERM:Konnet.EntityMaster.Read"
            // 2) "Konnet.EntityMaster.Read" (implicit permission)

            const string prefix = "PERM:";
            var permission = policyName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                ? policyName[prefix.Length..]
                : policyName;

            if (string.IsNullOrWhiteSpace(permission))
                return Task.FromResult<AuthorizationPolicy?>(null);

            // Heuristic: if it looks like a permission code, build a permission policy.
            if (permission.Contains('.') && !permission.Contains(' '))
            {
                var policy = new AuthorizationPolicyBuilder(_authenticationMode.ToString())
                    .RequireAuthenticatedUser()
                    .AddRequirements(new PermissionRequirement(permission))
                    .Build();

                return Task.FromResult<AuthorizationPolicy?>(policy);
            }

            #endregion

            return Task.FromResult<AuthorizationPolicy?>(null);
        }
    }
}
