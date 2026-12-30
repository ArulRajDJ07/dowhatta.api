using DoWhatta.Platform.Core.Runtime.Abstractions;
using DoWhatta.Platform.Core.Runtime.Exceptions;
using DoWhatta.Platform.Core.Runtime.Services;
using DoWhatta.Platform.Core.Runtime.Settings;
using DoWhatta.Platform.DTO.Runtime.Models;
using Microsoft.Extensions.Options;
using Xunit;

namespace DoWhatta.API.Product.Tests
{
    /// <summary>A role with no page on a platform gets a 403-mapped RuntimeAccessDeniedException, never a plain 500.</summary>
    public class PortalNoAccessTests
    {
        private sealed class Identity(params string[] roles) : IRuntimeIdentityResolver
        {
            public string GetUserId() => "u1";
            public string? GetDisplayName() => "User";
            public long GetOrganizationIdOrThrow() => 1;
            public IReadOnlyCollection<string> GetRoleKeys() => roles;
        }

        private sealed class Store(ApplicationContextSnapshotDto snapshot) : IApplicationContextSnapshotStore
        {
            public Task<ApplicationContextSnapshotDto?> GetActiveSnapshot(long o, long p, CancellationToken ct) => Task.FromResult<ApplicationContextSnapshotDto?>(snapshot);
            public Task<ApplicationContextSnapshotDto?> GetSnapshotById(string id, CancellationToken ct) => Task.FromResult<ApplicationContextSnapshotDto?>(snapshot);
        }

        private static ApplicationContextSnapshotDto Snapshot(bool portalGroupWithoutRoute) => new()
        {
            IsActive = true,
            ProductId = 1,
            LandingRoute = "onboarding/role",
            RoutingPolicy = { MutationAllowed = false, AuthorizationMode = "SnapshotOnly" },
            Roles = { new RoleDto { RoleKey = "Admin", Name = "Admin" }, new RoleDto { RoleKey = "FieldPartner", Name = "Field Partner" } },
            Features = { new FeatureDto { Key = "admin", Name = "Admin", AllowedRoles = { "Admin" },
                Pages = { new PageDto { Key = "dash", Name = "Dashboard", Route = "admin/dashboard", AllowedRoles = { "Admin" } } } } },
            Navigation = { Items =
            {
                new NavigationItemDto { Id = 1, Platform = "Portal", Name = "Dashboard", Route = "admin/dashboard", PageKey = "dash" },
                // A group header: no page or feature of its own, so every role "may see" it, but it leads nowhere.
                // (Platform omitted = not on the Portal: only added to the Portal when the test asks.)
                new NavigationItemDto { Id = 2, Platform = portalGroupWithoutRoute ? "Portal" : "Mobile", Name = "Manage" },
            } },
        };

        private static Task<ApplicationRuntimeContextDto> Build(ApplicationContextSnapshotDto s, string role, string platform) =>
            new RuntimeContextService(new Identity(role), new Store(s), Options.Create(new RuntimeSettings { DeploymentProductId = 1 }))
                .BuildRuntimeContext(1, 1, platform, CancellationToken.None);

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task Role_with_no_portal_page_is_denied_not_a_server_error(bool groupHeaderOnPortal)
        {
            await Assert.ThrowsAsync<RuntimeAccessDeniedException>(() => Build(Snapshot(groupHeaderOnPortal), "FieldPartner", "Portal"));
        }

        [Fact]
        public async Task Admin_still_opens_the_portal()
        {
            var ctx = await Build(Snapshot(true), "Admin", "Portal");
            Assert.Equal("admin/dashboard", ctx.ApplicationState.LandingRoute);
        }
    }
}
