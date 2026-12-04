using DoWhatta.Platform.Core.DependencyInjection;

namespace DoWhatta.Platform.Core.Runtime.Abstractions
{
    public interface IRuntimeIdentityResolver : IscopedService
    {
        string GetUserId();
        string? GetDisplayName();
        long GetOrganizationIdOrThrow();
        IReadOnlyCollection<string> GetRoleKeys();
    }
}