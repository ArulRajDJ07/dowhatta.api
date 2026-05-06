using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.Platform.Data.Base;
using DoWhatta.Platform.Entities;
using Microsoft.EntityFrameworkCore;

namespace DoWhatta.API.Data.Repositories
{
    public class ProductFeatureRepository(DoWhattaDBContext applicationDbContext)
        : BaseRepository<ProductFeature>(applicationDbContext), IProductFeatureRepository
    {
        private readonly DoWhattaDBContext _context = applicationDbContext;
        public async Task<ProductFeature?> FindByProductFeatureByID(int ProductID, int? ProductFeatureID)
        {
            return await DbSet.AsNoTracking()
               .FirstOrDefaultAsync(t =>
                   t.ProductId == ProductID &&
                   (ProductFeatureID == null || ProductFeatureID == 0 || t.Id == ProductFeatureID));
        }

        public async Task<List<ProductFeature>> GetallProductFeatures(int ProductID)
        {
            return await DbSet.AsNoTracking().Where(x => x.ProductId == ProductID).ToListAsync();
        }
    }
}
