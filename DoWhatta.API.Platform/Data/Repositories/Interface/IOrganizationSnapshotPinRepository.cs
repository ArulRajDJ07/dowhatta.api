using DoWhatta.Platform.Core.DependencyInjection;
using DoWhatta.Platform.Data.Base;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Data.Repositories.Interface
{
    public interface IOrganizationSnapshotPinRepository : IBaseRepository<OrganizationSnapshotPin>, IscopedService
    {
        Task<OrganizationSnapshotPin?> Get(int organizationId, int productId);
        Task<List<OrganizationSnapshotPin>> ListByProduct(int productId);
        Task Remove(OrganizationSnapshotPin pin);
    }
}
