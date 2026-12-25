using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.Platform.Core.Common;
using DoWhatta.Platform.Core.DependencyInjection;

namespace DoWhatta.API.Studio
{
    public interface IStudioProductAccess
    {
        /// <summary>Throws <see cref="KeyNotFoundException"/> (404) unless the product exists and belongs to the caller's organization.</summary>
        Task EnsureAsync(int productId, CancellationToken ct = default);
    }

    /// <summary>
    /// Which products a signed-in caller may work on in Studio: the ones of their own organization (Product.OrganizationID against the
    /// token's org_id claim). A product of another organization, an unknown product and a token with no organization all answer the same
    /// 404, so the caller cannot tell which products exist.
    /// Not covered: users of the same organization. Runtime users (Konnet partners) carry an org_id too, so inside one organization
    /// this does not separate builders from app users; that needs a Studio role (see the PR description).
    /// </summary>
    public sealed class StudioProductAccess(IProductRepository products, IUserContextProvider userContext) : IStudioProductAccess, IscopedService
    {
        public async Task EnsureAsync(int productId, CancellationToken ct = default)
        {
            if (userContext.OrganizationId is not long org || org <= 0 || org > int.MaxValue
                || await products.FindByProductID((int)org, productId) is null)
                throw new KeyNotFoundException($"Product {productId} not found.");
        }
    }
}
