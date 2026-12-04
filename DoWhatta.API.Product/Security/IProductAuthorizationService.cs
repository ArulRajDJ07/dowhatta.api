using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace DoWhatta.API.Product.Security
{
    public interface IProductAuthorizationService
    {
        Task<bool> IsUserActiveForProductAsync(string platformUserId, long organizationId, long productId, CancellationToken ct);
        Task<IReadOnlyCollection<string>> GetUserRolesAsync(string platformUserId, long organizationId, long productId, CancellationToken ct);
        Task<bool> HasPermissionAsync(string platformUserId, long organizationId, long productId, string permissionCode, CancellationToken ct);
    }
}
