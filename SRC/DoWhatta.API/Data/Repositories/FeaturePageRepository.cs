using DoWhatta.Platform.Data.Base;
using DoWhatta.Platform.Entities;
using DoWhatta.API.Data.Repositories.Interface;
using Microsoft.EntityFrameworkCore;

namespace DoWhatta.API.Data.Repositories
{
    public class FeaturePageRepository(DoWhattaDBContext applicationDbContext)
    : BaseRepository<FeaturePage>(applicationDbContext), IFeaturePageRepository
    {
        private readonly DoWhattaDBContext _context = applicationDbContext;
        public async Task<FeaturePage?> FindByFeaturePageByID(int FeaturePageID, int? ProductFeatureID)
        {
            return await DbSet.AsNoTracking()
               .FirstOrDefaultAsync(t =>
                   t.Id == FeaturePageID &&
                   (ProductFeatureID == null || ProductFeatureID == 0 || t.ProductFeatureId == ProductFeatureID));
        }

        public async Task<List<FeaturePage>> GetallFeaturePages(int FeaturePageID)
        {
            return await DbSet.AsNoTracking().Where(x => x.ProductFeatureId == FeaturePageID).ToListAsync();
        }
    }
}

