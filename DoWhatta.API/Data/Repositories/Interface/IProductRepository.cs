using DoWhatta.Platform.Core.DependencyInjection;
using DoWhatta.Platform.Data.Base;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Data.Repositories.Interface
{
    public interface IProductRepository : IBaseRepository<Product>,IscopedService
    {
        public Task<List<Product>> GetallProductByOrganization(int OrgainizationID);
        public Task<Product?> FindByProductID(long Orgainization, long ProductID);
    }
}
