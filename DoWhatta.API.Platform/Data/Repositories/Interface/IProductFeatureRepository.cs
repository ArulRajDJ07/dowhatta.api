using DoWhatta.Platform.Core.DependencyInjection;
using DoWhatta.Platform.Data.Base;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Data.Repositories.Interface
{
    public interface IProductFeatureRepository : IBaseRepository<ProductFeature>, IscopedService
    {
        public Task<List<ProductFeature>> GetallProductFeatures(int ProductID);
        public Task<ProductFeature?> FindByProductFeatureByID(int ProductID, int ? ProductFeatureID);
    }
}
