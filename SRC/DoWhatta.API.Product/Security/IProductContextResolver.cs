using System.Security.Claims;

namespace DoWhatta.API.Product.Security
{
    public interface IProductContextResolver
    {
        long ResolveOrganizationId(ClaimsPrincipal user);
        long ResolveProductId(ClaimsPrincipal user);
        string? ResolvePlatformUserId(ClaimsPrincipal user);
    }
}
