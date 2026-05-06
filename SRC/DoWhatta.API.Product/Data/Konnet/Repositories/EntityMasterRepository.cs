using DoWhatta.Platform.Data.Base;
using DoWhatta.Platform.Entities;
using Microsoft.EntityFrameworkCore;
using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;

namespace DoWhatta.API.Product.Data.Konnet.Repositories;

public class EntityMasterRepository(DoWhattaProductDBContext context)
    : BaseRepository<EntityMaster>(context), IEntityMasterRepository
{

    private readonly DoWhattaProductDBContext _context = context;

    public async Task<int> AddRangeAsync(ICollection<EntityMaster> entityMasters)
    {
        await DbSet.AddRangeAsync(entityMasters);
        return await _context.SaveChangesAsync();
    }

    public async Task<List<EntityMaster>> GetallAvailableEntities(int ProductId)
    {
        return await DbSet.AsNoTracking().Where(x => x.ProductId == ProductId).ToListAsync();
    }
}