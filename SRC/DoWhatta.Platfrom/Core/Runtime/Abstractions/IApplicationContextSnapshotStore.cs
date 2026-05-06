using DoWhatta.Platform.Core.DependencyInjection;
using DoWhatta.Platform.DTO.Runtime.Models;

namespace DoWhatta.Platform.Core.Runtime.Abstractions
{
    public interface IApplicationContextSnapshotStore : IsingletonService
    {
        Task<ApplicationContextSnapshotDto?> GetActiveSnapshot(long organizationId, long productId, CancellationToken ct);
        Task<ApplicationContextSnapshotDto?> GetSnapshotById(string snapshotId, CancellationToken ct);
    }
}
