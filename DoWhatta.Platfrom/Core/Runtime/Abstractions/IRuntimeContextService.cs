using DoWhatta.Platform.Core.DependencyInjection;
using DoWhatta.Platform.DTO.Runtime.Models;

namespace DoWhatta.Platform.Core.Runtime.Abstractions
{
    public interface IRuntimeContextService : IscopedService
    {
        Task<ApplicationRuntimeContextDto> BuildRuntimeContext(long? organizationId, long? productId, CancellationToken ct);
    }
}
