using DoWhatta.Platform.Data.Base;
using DoWhatta.Platform.Entities;
using DoWhatta.API.Repositories.Interface;
using Microsoft.EntityFrameworkCore;

namespace DoWhatta.API.Data.Repositories;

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