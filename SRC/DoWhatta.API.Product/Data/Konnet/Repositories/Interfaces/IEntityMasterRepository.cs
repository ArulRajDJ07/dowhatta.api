using DoWhatta.Platform.Data.Base;
using DoWhatta.Platform.Core.DependencyInjection;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;

public interface IEntityMasterRepository : IBaseRepository<EntityMaster>, IscopedService
{
    // Add custom methods here if needed

    public Task<List<EntityMaster>> GetallAvailableEntities(int ProductId);
    public Task<int> AddRangeAsync(ICollection<EntityMaster> entityMasters);
}