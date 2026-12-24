using System.Security.Claims;
using DoWhatta.API.Product.Guard;
using DoWhatta.Platform.Core.Runtime.Abstractions;
using DoWhatta.API.Product.Security;
using DoWhatta.Platform.DTO.Runtime.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace DoWhatta.API.Product.Tests
{
    public class ReadGuardTests
    {
        private static string Load(string url) => "{\"events\":{\"OnLoad\":[{\"action\":\"callApi\",\"url\":\"" + url + "\",\"httpMethod\":\"GET\",\"bindAs\":\"list\"}]}}";

        private static ApplicationContextSnapshotDto Snapshot(bool withRoles = true)
        {
            var s = new ApplicationContextSnapshotDto
            {
                SnapshotId = Guid.NewGuid().ToString("N"),
                Features =
                {
                    new FeatureDto { Key = "f", Pages =
                    {
                        new PageDto { Key = "all-tasks", AllowedRoles = { "Admin" }, WorkflowJson = Load("/api/product/partnertask/GetAll") },
                        new PageDto { Key = "task-details", AllowedRoles = { "Admin", "FieldPartner" }, WorkflowJson = Load("/api/product/partnertask/{{Route.id}}") },
                        new PageDto { Key = "promote", AllowedRoles = { "Admin", "BrandPartner" }, WorkflowJson = Load("/api/product/apartments/GetAll") },
                    } }
                }
            };
            if (withRoles)
            {
                s.Roles.Add(new RoleDto { RoleKey = "Admin", Permissions = { "page.all-tasks.view", "page.promote.view", "page.task-details.view" } });
                s.Roles.Add(new RoleDto { RoleKey = "BrandPartner", Permissions = { "page.promote.view" } });
                s.Roles.Add(new RoleDto { RoleKey = "FieldPartner", Permissions = { "page.task-details.view" } });
            }
            return s;
        }

        private sealed class FakeStore(ApplicationContextSnapshotDto s) : IApplicationContextSnapshotStore
        {
            public Task<ApplicationContextSnapshotDto?> GetActiveSnapshot(long o, long p, CancellationToken ct) => Task.FromResult<ApplicationContextSnapshotDto?>(s);
            public Task<ApplicationContextSnapshotDto?> GetSnapshotById(string id, CancellationToken ct) => Task.FromResult<ApplicationContextSnapshotDto?>(s);
        }

        private sealed class FakeContext : IProductContextResolver
        {
            public long ResolveOrganizationId(ClaimsPrincipal u) => 1;
            public long ResolveProductId(ClaimsPrincipal u) => 1;
            public string? ResolvePlatformUserId(ClaimsPrincipal u) => null;
        }

        private sealed class NoProduct : IProductContextResolver
        {
            public long ResolveOrganizationId(ClaimsPrincipal u) => 1;
            public long ResolveProductId(ClaimsPrincipal u) => 0;
            public string? ResolvePlatformUserId(ClaimsPrincipal u) => null;
        }

        private static async Task<(int status, bool ran)> Get(string path, string role, bool withRoles = true, IProductContextResolver? resolver = null, Dictionary<string, string?>? cfg = null)
        {
            var http = new DefaultHttpContext();
            http.Request.Method = "GET";
            http.Request.Path = path;
            http.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Role, role)], "test"));
            var ctx = new ResourceExecutingContext(new ActionContext(http, new RouteData(), new ActionDescriptor()), [], []);
            var filter = new ReadGuardFilter(new FakeStore(Snapshot(withRoles)), resolver ?? new FakeContext(), new ConfigurationBuilder().AddInMemoryCollection(cfg ?? []).Build(), NullLogger<ReadGuardFilter>.Instance);
            var ran = false;
            await filter.OnResourceExecutionAsync(ctx, () => { ran = true; return Task.FromResult(new ResourceExecutedContext(ctx, [])); });
            return (ctx.Result is ObjectResult o ? o.StatusCode ?? 0 : 0, ran);
        }

        [Theory]
        [InlineData("FieldPartner", "/api/product/partnertask/GetAll")]
        [InlineData("BrandPartner", "/api/product/partnertask/GetAll")]
        [InlineData("FieldPartner", "/api/product/apartments/GetAll")]
        [InlineData("ApartmentPartner", "/api/product/apartments/GetAll")]
        [InlineData("FieldPartner", "/api/product/fieldpartner/GetAll")]   // no page loads it
        public async Task Full_lists_are_refused_to_roles_without_a_page_for_them(string role, string path)
        {
            var (status, ran) = await Get(path, role);
            Assert.False(ran);
            Assert.Equal(403, status);
        }

        [Theory]
        [InlineData("Admin", "/api/product/partnertask/GetAll")]
        [InlineData("Admin", "/api/product/apartments/GetAll")]
        [InlineData("BrandPartner", "/api/product/apartments/GetAll")]
        [InlineData("Admin", "/api/product/fieldpartner/GetAll")]   // Admin keeps lists no page loads
        [InlineData("FieldPartner", "/api/product/partnertask/mine")]
        [InlineData("FieldPartner", "/api/product/apartments/listed")]
        public async Task Allowed_roles_and_per_user_endpoints_pass(string role, string path)
        {
            var (status, ran) = await Get(path, role);
            Assert.True(ran);
            Assert.Equal(0, status);
        }

        [Fact]
        public async Task A_product_without_roles_in_its_snapshot_is_unchanged()
        {
            Assert.True((await Get("/api/product/partnertask/GetAll", "FieldPartner", withRoles: false)).ran);
        }

        [Fact]
        public async Task A_task_details_page_does_not_open_the_whole_task_list()
        {
            Assert.Equal(403, (await Get("/api/product/partnertask/GetAll", "FieldPartner")).status);
            Assert.Equal(403, (await Get("/api/product/partnertask/getall", "FieldPartner")).status);
        }

        [Fact]
        public async Task Unknown_product_uses_the_configured_one_or_the_deny_switch()
        {
            var none = new NoProduct();
            // default: unchanged (guard inactive)
            Assert.True((await Get("/api/product/partnertask/GetAll", "FieldPartner", resolver: none)).ran);
            // ReadGuard:ProductId finds the snapshot
            Assert.Equal(403, (await Get("/api/product/partnertask/GetAll", "FieldPartner", resolver: none, cfg: new() { ["ReadGuard:ProductId"] = "1" })).status);
            Assert.True((await Get("/api/product/partnertask/GetAll", "Admin", resolver: none, cfg: new() { ["ReadGuard:ProductId"] = "1" })).ran);
            // deny switch: only Admin without a snapshot
            var deny = new Dictionary<string, string?> { ["ReadGuard:DenyWithoutSnapshot"] = "true" };
            Assert.Equal(403, (await Get("/api/product/partnertask/GetAll", "FieldPartner", resolver: none, cfg: deny)).status);
            Assert.True((await Get("/api/product/partnertask/GetAll", "Admin", resolver: none, cfg: deny)).ran);
        }
    }
}
