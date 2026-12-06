using DoWhatta.Platform.Core.DependencyInjection;
using DoWhatta.Platform.Data.Base;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Data.Repositories.Interface
{
    public interface IProductRoleRepository : IBaseRepository<ProductRole>, IscopedService
    {
        Task<List<ProductRole>> ListByProduct(int productId, CancellationToken ct = default);
        Task<ProductRole?> Get(int productId, int roleId, CancellationToken ct = default);
        Task<bool> KeyExists(int productId, string roleKey, int? exceptRoleId, CancellationToken ct = default);
        Task<List<ProductRoleAccess>> ListAccess(IReadOnlyCollection<int> roleIds, CancellationToken ct = default);
        /// <summary>Replaces every access row of a role with <paramref name="access"/>.</summary>
        Task ReplaceAccess(int roleId, IReadOnlyCollection<ProductRoleAccess> access, CancellationToken ct = default);
    }
}
