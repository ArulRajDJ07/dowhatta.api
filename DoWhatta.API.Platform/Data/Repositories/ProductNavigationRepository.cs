using DoWhatta.API.Data.Repositories.Interface;
    using DoWhatta.API.Repositories.Interface;
    using DoWhatta.Platform.Data.Base;
    using DoWhatta.Platform.Entities;
using Microsoft.EntityFrameworkCore;

    namespace DoWhatta.API.Data.Repositories;

  
public class ProductNavigationRepository(DoWhattaDBContext context)
       : BaseRepository<ProductNavigation>(context), IProductNavigationRepository
{
    private readonly DoWhattaDBContext _context = context;

    public async Task<int> AddRangeAsync(ICollection<ProductNavigation> ProductnavigationList)
    {
        await DbSet.AddRangeAsync(ProductnavigationList);
        return await _context.SaveChangesAsync();
    }

    public async Task<ProductNavigation?> FindByFieldByID(int NavigationId, int? ProductId)
    {
        return await DbSet.AsNoTracking()
           .FirstOrDefaultAsync(t =>
               t.Id == NavigationId &&
               (ProductId == null || ProductId == 0 || t.ProductId == ProductId));
    }
    public async Task<List<ProductNavigation>> GetAllAsync(int ProductId)
    {
        return await DbSet.AsNoTracking().Where(x => x.ProductId == ProductId).OrderBy(x => x.DisplayOrder).ToListAsync();
    }

}