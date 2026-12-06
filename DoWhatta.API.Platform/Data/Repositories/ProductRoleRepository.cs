using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.Platform.Core.DependencyInjection;
using DoWhatta.Platform.Data.Base;
using DoWhatta.Platform.Entities;
using Microsoft.EntityFrameworkCore;

namespace DoWhatta.API.Data.Repositories
{
    public class ProductRoleRepository(DoWhattaDBContext context)
        : BaseRepository<ProductRole>(context), IProductRoleRepository, IscopedService
    {
        public Task<List<ProductRole>> ListByProduct(int productId, CancellationToken ct = default) =>
            DbSet.AsNoTracking()
                .Where(r => r.ProductId == productId)
                .OrderBy(r => r.DisplayOrder).ThenBy(r => r.Id)
                .ToListAsync(ct);

        public Task<ProductRole?> Get(int productId, int roleId, CancellationToken ct = default) =>
            DbSet.FirstOrDefaultAsync(r => r.ProductId == productId && r.Id == roleId, ct);

        public Task<bool> KeyExists(int productId, string roleKey, int? exceptRoleId, CancellationToken ct = default) =>
            DbSet.AnyAsync(r => r.ProductId == productId && r.RoleKey == roleKey && r.Id != exceptRoleId, ct);

        public Task<List<ProductRoleAccess>> ListAccess(IReadOnlyCollection<int> roleIds, CancellationToken ct = default) =>
            context.Set<ProductRoleAccess>().AsNoTracking()
                .Where(a => roleIds.Contains(a.ProductRoleId))
                .OrderBy(a => a.ProductRoleId).ThenBy(a => a.ProductFeatureId).ThenBy(a => a.FeaturePageId)
                .ToListAsync(ct);

        public async Task ReplaceAccess(int roleId, IReadOnlyCollection<ProductRoleAccess> access, CancellationToken ct = default)
        {
            var set = context.Set<ProductRoleAccess>();
            set.RemoveRange(await set.Where(a => a.ProductRoleId == roleId).ToListAsync(ct));
            foreach (var a in access)
            {
                a.Id = 0;
                a.ProductRoleId = roleId;
                set.Add(a);
            }
            await context.SaveChangesAsync(ct);
        }
    }
}
