using DoWhatta.Platform.Core.DependencyInjection;
using DoWhatta.Platform.Data.Base;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces
{
    public interface IApplicationContextSnapshotRepository : IBaseRepository<ApplicationContextSnapshot>, IscopedService
    {
        Task<ApplicationContextSnapshot?> GetActiveByProductId(int productId);
        Task<int> GetNextVersion(int productId);
        Task DeactivateAll(int productId);
    }
}
