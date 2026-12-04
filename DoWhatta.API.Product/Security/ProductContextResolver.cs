using DoWhatta.Platform.Core.Runtime.Settings;
using Microsoft.Extensions.Options;
using System.Security.Claims;

namespace DoWhatta.API.Product.Security
{
    public class ProductContextResolver(IOptions<RuntimeSettings> runtimeOptions) : IProductContextResolver
    {
        private readonly RuntimeSettings _settings = runtimeOptions.Value;

        public string? ResolvePlatformUserId(ClaimsPrincipal user)
        {
            #region UserId

            // Prefer configured claim type (default: "sub"), fall back to NameIdentifier
            return user.FindFirstValue(_settings.UserIdClaimType) ?? user.FindFirstValue(ClaimTypes.NameIdentifier);

            #endregion
        }

        public long ResolveOrganizationId(ClaimsPrincipal user)
        {
            #region OrganizationId

            var raw = user.FindFirstValue(_settings.OrganizationIdClaimType) ?? user.FindFirstValue("org") ?? user.FindFirstValue("organizationId");
            return long.TryParse(raw, out var id) ? id : 0;

            #endregion
        }

        public long ResolveProductId(ClaimsPrincipal user)
        {
            #region ProductId

            // Default: fixed per deployment (Runtime:DeploymentProductId)
            if (_settings.DeploymentProductId > 0)
                return _settings.DeploymentProductId;

            var raw = user.FindFirstValue("productId") ?? user.FindFirstValue("product") ?? user.FindFirstValue("pid");
            return long.TryParse(raw, out var id) ? id : 0;

            #endregion
        }
    }
}
