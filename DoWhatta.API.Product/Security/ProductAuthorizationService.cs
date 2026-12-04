using DoWhatta.API.Product.Data;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DoWhatta.API.Product.Security
{
    public class ProductAuthorizationService(DoWhattaProductDBContext db) : IProductAuthorizationService
    {
        public async Task<bool> IsUserActiveForProductAsync(string platformUserId, long organizationId, long productId, CancellationToken ct)
        {
            #region Query

            return await db.ProductUserAuthorizations
                .AsNoTracking()
                .AnyAsync(x => x.PlatformUserId == platformUserId
                    && x.OrganizationId == organizationId
                    && x.ProductId == productId
                    && x.IsActive, ct);

            #endregion
        }

        public async Task<IReadOnlyCollection<string>> GetUserRolesAsync(string platformUserId, long organizationId, long productId, CancellationToken ct)
        {
            #region Query

            var authId = await db.ProductUserAuthorizations
                .AsNoTracking()
                .Where(x => x.PlatformUserId == platformUserId
                    && x.OrganizationId == organizationId
                    && x.ProductId == productId
                    && x.IsActive)
                .Select(x => (int?)x.Id)
                .FirstOrDefaultAsync(ct);

            if (authId is null)
                return [];

            var roles = await db.ProductUserRoles
                .AsNoTracking()
                .Where(r => r.ProductUserAuthorizationId == authId.Value)
                .Select(r => r.RoleCode)
                .Distinct()
                .ToListAsync(ct);

            return roles;

            #endregion
        }

        public async Task<bool> HasPermissionAsync(string platformUserId, long organizationId, long productId, string permissionCode, CancellationToken ct)
        {
            #region Query

            var authId = await db.ProductUserAuthorizations
                .AsNoTracking()
                .Where(x => x.PlatformUserId == platformUserId
                    && x.OrganizationId == organizationId
                    && x.ProductId == productId
                    && x.IsActive)
                .Select(x => (int?)x.Id)
                .FirstOrDefaultAsync(ct);

            if (authId is null)
                return false;

            return await db.ProductUserPermissions
                .AsNoTracking()
                .AnyAsync(p => p.ProductUserAuthorizationId == authId.Value
                    && p.PermissionCode == permissionCode
                    && p.IsGranted, ct);

            #endregion
        }
    }
}
