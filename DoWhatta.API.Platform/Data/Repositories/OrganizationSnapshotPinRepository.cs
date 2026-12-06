using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.Platform.Core.DependencyInjection;
using DoWhatta.Platform.Data.Base;
using DoWhatta.Platform.Entities;
using Microsoft.EntityFrameworkCore;

namespace DoWhatta.API.Data.Repositories
{
    public class OrganizationSnapshotPinRepository(DoWhattaDBContext context)
        : BaseRepository<OrganizationSnapshotPin>(context), IOrganizationSnapshotPinRepository, IscopedService
    {
        public Task<OrganizationSnapshotPin?> Get(int organizationId, int productId) =>
            DbSet.FirstOrDefaultAsync(x => x.OrganizationId == organizationId && x.ProductId == productId);

        public Task<List<OrganizationSnapshotPin>> ListByProduct(int productId) =>
            DbSet.AsNoTracking().Where(x => x.ProductId == productId).OrderBy(x => x.OrganizationId).ToListAsync();

        public async Task Remove(OrganizationSnapshotPin pin)
        {
            DbSet.Remove(pin);
            await context.SaveChangesAsync();
        }
    }
}
