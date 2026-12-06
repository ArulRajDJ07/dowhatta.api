using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;
using DoWhatta.Platform.Core.DependencyInjection;
using DoWhatta.Platform.Data.Base;
using DoWhatta.Platform.Entities;
using Microsoft.EntityFrameworkCore;

namespace DoWhatta.API.Product.Data.Konnet.Repositories
{
    public class ApplicationContextSnapshotRepository(DoWhattaProductDBContext applicationDbContext)
        : BaseRepository<ApplicationContextSnapshot>(applicationDbContext), IApplicationContextSnapshotRepository, IscopedService
    {
        #region Fields

        private readonly DoWhattaProductDBContext _context = applicationDbContext;

        #endregion

        #region Queries

        public async Task<ApplicationContextSnapshot?> GetActiveByProductId(int productId)
        {
            return await DbSet.AsNoTracking()
                .Where(x => x.ProductId == productId && x.IsActive)
                .OrderByDescending(x => x.Version)
                .FirstOrDefaultAsync();
        }

        public async Task<ApplicationContextSnapshot?> GetPinned(int organizationId, int productId)
        {
            return await (from pin in _context.Set<OrganizationSnapshotPin>().AsNoTracking()
                          join snap in DbSet.AsNoTracking() on pin.SnapshotId equals snap.Id
                          where pin.OrganizationId == organizationId && pin.ProductId == productId && snap.ProductId == productId
                          select snap)
                .FirstOrDefaultAsync();
        }

        public async Task<int> GetNextVersion(int productId)
        {
            var last = await DbSet.AsNoTracking()
                .Where(x => x.ProductId == productId)
                .OrderByDescending(x => x.Version)
                .Select(x => x.Version)
                .FirstOrDefaultAsync();

            return last <= 0 ? 1 : last + 1;
        }

        #endregion

        #region Commands

        public async Task DeactivateAll(int productId)
        {
            var items = await DbSet
                .Where(x => x.ProductId == productId && x.IsActive)
                .ToListAsync();

            if (items.Count == 0) return;

            foreach (var s in items)
            {
                s.IsActive = false;
            }

            await _context.SaveChangesAsync();
        }

        #endregion
    }
}
