using DoWhatta.Platform.Core.DependencyInjection;
using DoWhatta.Platform.DTO.Runtime.Models;

namespace DoWhatta.Platform.Core.Runtime.Abstractions
{
    public interface IRuntimeContextService : IscopedService
    {
        Task<ApplicationRuntimeContextDto> BuildRuntimeContext(long? organizationId, long? productId, CancellationToken ct);

        /// <summary>
        /// Same as <see cref="BuildRuntimeContext(long?, long?, CancellationToken)"/>, with the navigation narrowed to one
        /// platform ("Portal" or "Mobile"). A null or empty platform returns every menu.
        /// </summary>
        Task<ApplicationRuntimeContextDto> BuildRuntimeContext(long? organizationId, long? productId, string? platform, CancellationToken ct);
    }
}
