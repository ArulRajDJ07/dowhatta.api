using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.Platform.Core.DependencyInjection;
using DoWhatta.Platform.Data.Base;
using DoWhatta.Platform.Entities;
using Microsoft.EntityFrameworkCore;

namespace DoWhatta.API.Data.Repositories
{
    public class ApplicationContextSnapshotRepository(DoWhattaDBContext applicationDbContext)
        : BaseRepository<ApplicationContextSnapshot>(applicationDbContext), IApplicationContextSnapshotRepository, IscopedService
    {
        #region Fields

        private readonly DoWhattaDBContext _context = applicationDbContext;

        #endregion

        #region Queries

        public async Task<ApplicationContextSnapshot?> GetActiveByProductId(int productId)
        {
            return await DbSet.AsNoTracking()
                .Where(x => x.ProductId == productId && x.IsActive)
                .OrderByDescending(x => x.Version)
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

        #region Versions

        public Task<List<ApplicationContextSnapshot>> ListVersions(int productId) =>
            DbSet.AsNoTracking()
                .Where(x => x.ProductId == productId)
                .OrderByDescending(x => x.Version)
                .Select(x => new ApplicationContextSnapshot
                {
                    Id = x.Id,
                    ProductId = x.ProductId,
                    Version = x.Version,
                    IsActive = x.IsActive,
                    PublishedAt = x.PublishedAt
                })
                .ToListAsync();

        public Task<ApplicationContextSnapshot?> GetByVersion(int productId, int version) =>
            DbSet.AsNoTracking().FirstOrDefaultAsync(x => x.ProductId == productId && x.Version == version);

        public async Task Activate(int productId, int version)
        {
            var rows = await DbSet.Where(x => x.ProductId == productId && (x.IsActive || x.Version == version)).ToListAsync();
            foreach (var row in rows) row.IsActive = row.Version == version;
            await _context.SaveChangesAsync();
        }

        #endregion
    }
}
