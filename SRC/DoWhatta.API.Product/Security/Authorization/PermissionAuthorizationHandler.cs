using Microsoft.AspNetCore.Authorization;
using System.Threading.Tasks;

namespace DoWhatta.API.Product.Security.Authorization
{
    public class PermissionAuthorizationHandler(
        IProductAuthorizationService authService,
        IProductContextResolver contextResolver)
        : AuthorizationHandler<PermissionRequirement>
    {
        protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, PermissionRequirement requirement)
        {
            #region Context

            var platformUserId = contextResolver.ResolvePlatformUserId(context.User);
            if (string.IsNullOrWhiteSpace(platformUserId))
                return;

            var orgId = contextResolver.ResolveOrganizationId(context.User);
            var productId = contextResolver.ResolveProductId(context.User);
            if (orgId <= 0 || productId <= 0)
                return;

            #endregion

            #region Active Check

            var isActive = await authService.IsUserActiveForProductAsync(platformUserId, orgId, productId, default);
            if (!isActive)
                return;

            #endregion

            #region Permission Check

            var allowed = await authService.HasPermissionAsync(platformUserId, orgId, productId, requirement.PermissionCode, default);

            if (allowed)
                context.Succeed(requirement);

            #endregion
        }
    }
}
