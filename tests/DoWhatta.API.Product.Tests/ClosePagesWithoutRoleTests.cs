using DoWhatta.Platform.Core.Runtime.Abstractions;
using DoWhatta.Platform.Core.Runtime.Services;
using DoWhatta.Platform.Core.Runtime.Settings;
using DoWhatta.Platform.DTO.Runtime.Models;
using Microsoft.Extensions.Options;
using Xunit;

namespace DoWhatta.API.Product.Tests
{
    /// <summary>Runtime:ClosePagesWithoutRole, for products made in Studio: a page that names no role is closed; off, nothing changes.</summary>
    public class ClosePagesWithoutRoleTests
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

        private static ApplicationContextSnapshotDto Snapshot() => new()
        {
            IsActive = true,
            ProductId = 1,
            LandingRoute = "courses/list",
            RoutingPolicy = { MutationAllowed = false, AuthorizationMode = "SnapshotOnly" },
            Roles = { new RoleDto { RoleKey = "Learner", Name = "Learner" } },
            Features =
            {
                new FeatureDto { Key = "courses", Name = "Courses", AllowedRoles = { "Learner" },
                    Pages = { new PageDto { Key = "list", Name = "Course list", Route = "courses/list", AllowedRoles = { "Learner" } } } },
                new FeatureDto { Key = "faq", Name = "FAQ",
                    Pages = { new PageDto { Key = "faq", Name = "FAQ", Route = "faq" } } },
            },
            Navigation = { Items =
            {
                new NavigationItemDto { Id = 1, Platform = "Mobile", Name = "Course list", Route = "courses/list", PageKey = "list" },
                new NavigationItemDto { Id = 2, Platform = "Mobile", Name = "FAQ", Route = "faq", PageKey = "faq" },
            } },
        };

        private static Task<ApplicationRuntimeContextDto> Build(bool closed, params string[] roles) =>
            new RuntimeContextService(new Identity(roles), new Store(Snapshot()), Options.Create(new RuntimeSettings { DeploymentProductId = 1, ClosePagesWithoutRole = closed }))
                .BuildRuntimeContext(1, 1, "Mobile", CancellationToken.None);

        [Fact]
        public async Task Off_by_default_a_page_without_a_role_is_open_to_a_signed_in_user()
        {
            var ctx = await Build(false, "Learner");
            Assert.Contains("faq", ctx.FeatureSet.EnabledFeatureKeys);
            Assert.Contains(ctx.NavigationModel.Items, i => i.Name == "FAQ");
        }

        [Fact]
        public async Task Closed_a_page_without_a_role_is_hidden_but_the_users_own_pages_stay()
        {
            var ctx = await Build(true, "Learner");
            Assert.DoesNotContain("faq", ctx.FeatureSet.EnabledFeatureKeys);
            Assert.DoesNotContain(ctx.NavigationModel.Items, i => i.Name == "FAQ");
            Assert.Contains("courses", ctx.FeatureSet.EnabledFeatureKeys);
            Assert.Equal("courses/list", ctx.ApplicationState.LandingRoute);
        }
    }
}
