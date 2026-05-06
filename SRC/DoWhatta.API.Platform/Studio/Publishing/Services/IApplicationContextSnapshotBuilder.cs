using DoWhatta.API.Studio.Publishing.Models;
using DoWhatta.Platform.Core.DependencyInjection;

namespace DoWhatta.API.Studio.Publishing.Services
{
    public interface IApplicationContextSnapshotBuilder : IscopedService
    {
        Task<ApplicationContextSnapshotPayload> Build(int productId, CancellationToken cancellationToken = default);
    }
}
