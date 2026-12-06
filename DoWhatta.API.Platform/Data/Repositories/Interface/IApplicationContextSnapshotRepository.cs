using DoWhatta.Platform.Core.DependencyInjection;
using DoWhatta.Platform.Data.Base;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Data.Repositories.Interface
{
    public interface IApplicationContextSnapshotRepository : IBaseRepository<ApplicationContextSnapshot>, IscopedService
    {
        Task<ApplicationContextSnapshot?> GetActiveByProductId(int productId);
        Task<int> GetNextVersion(int productId);
        Task DeactivateAll(int productId);

        /// <summary>Snapshots of a product, newest first, without their payload.</summary>
        Task<List<ApplicationContextSnapshot>> ListVersions(int productId);
        Task<ApplicationContextSnapshot?> GetByVersion(int productId, int version);
        /// <summary>Makes one version the product's only active version.</summary>
        Task Activate(int productId, int version);
    }
}
