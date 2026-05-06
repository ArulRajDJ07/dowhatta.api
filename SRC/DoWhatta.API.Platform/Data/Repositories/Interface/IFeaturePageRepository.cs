using DoWhatta.Platform.Core.DependencyInjection;
using DoWhatta.Platform.Data.Base;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Data.Repositories.Interface;

public interface IFeaturePageRepository : IBaseRepository<FeaturePage>, IscopedService
{
    // Add custom methods here if needed
    public Task<List<FeaturePage>> GetallFeaturePages(int FeaturePageID);
    public Task<FeaturePage?> FindByFeaturePageByID(int FeaturePageID, int? ProductFeatureID);
}