using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.Platform.Data.Base;
using DoWhatta.Platform.Entities;
using Microsoft.EntityFrameworkCore;

namespace DoWhatta.API.Data.Repositories
{
    public class ProductRepository(DoWhattaDBContext applicationDbContext) 
        : BaseRepository<Product>(applicationDbContext), IProductRepository
    {
        private readonly DoWhattaDBContext _context = applicationDbContext;
        public async Task<Product?> FindByProductID(long organizationId, long productId)
        {
            return await DbSet.AsNoTracking().FirstOrDefaultAsync(t =>
                           t.OrganizationID == organizationId &&
                           t.Id == productId);
        }

        public async Task<List<Product>> GetallProductByOrganization(int organizationId)
        {
            return await DbSet.AsNoTracking().Where(x => x.OrganizationID == organizationId).ToListAsync();
        }
    }
}
