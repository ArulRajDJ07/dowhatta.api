using System.Security.Claims;
using System.Text;
using System.Text.Json.Nodes;
using DoWhatta.API.Product.Apps.Konnet.Features.Home;
using DoWhatta.API.Product.Guard;
using DoWhatta.API.Product.Security;
using DoWhatta.Platform.Core.Runtime.Abstractions;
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
    public class GuardTests
    {
        private const string Save = "{\"mode\":\"internal\",\"url\":\"/api/product/partnertask\",\"method\":\"POST\"}";
        private const string Rows = "{\"rowActions\":[{\"key\":\"done\",\"httpMethod\":\"PATCH\",\"url\":\"/api/product/partnertask/{{Row.id}}/status\"}]}";

        private static ApplicationContextSnapshotDto Snapshot() => new()
        {
            SnapshotId = Guid.NewGuid().ToString("N"),
            Roles =
            {
                new RoleDto { RoleKey = "Admin", Permissions = { "page.tasks/add.view", "page.tasks/add.edit", "page.tasks.view" } },
                new RoleDto { RoleKey = "FieldPartner", Permissions = { "page.tasks.view" } },
            },
            Features =
            {
                new FeatureDto
                {
                    Key = "partner-tasks",
                    Pages =
                    {
                        new PageDto
                        {
                            Key = "tasks/add", Route = "tasks/add", AllowedRoles = { "Admin" }, SaveConfigJson = Save,
                            Sections = { new SectionDto { Fields =
                            {
                                new FieldDto { EntityFieldName = "Title", Name = "Title", FieldType = "TextBox", IsRequired = true, IsVisible = true,
                                               ValidationRulesJson = "{\"maxLength\":10}" },
                                new FieldDto { EntityFieldName = "Latitude", Name = "Latitude", FieldType = "Number", IsVisible = true,
                                               ValidationRulesJson = "{\"min\":-90,\"max\":90}" },
                                new FieldDto { EntityFieldName = "Address", Name = "Address", FieldType = "TextArea", IsRequired = true, IsVisible = true,
                                               RenderConditionExpression = "{{Fields.TaskType}} == 'Visit'" },
                            } } }
                        },
                        new PageDto { Key = "tasks", Route = "tasks", AllowedRoles = { "Admin", "FieldPartner" }, WorkflowJson = Rows }
                    }
                }
            }
        };

        private sealed class FakeStore(ApplicationContextSnapshotDto s) : IApplicationContextSnapshotStore
        {
            public Task<ApplicationContextSnapshotDto?> GetActiveSnapshot(long o, long p, CancellationToken ct) => Task.FromResult<ApplicationContextSnapshotDto?>(s);
            public Task<ApplicationContextSnapshotDto?> GetSnapshotById(string id, CancellationToken ct) => Task.FromResult<ApplicationContextSnapshotDto?>(s);
        }

        private sealed class FakeContext : IProductContextResolver
        {
            public long ResolveOrganizationId(ClaimsPrincipal u) => long.TryParse(u.FindFirstValue("org_id"), out var o) ? o : 0;
            public long ResolveProductId(ClaimsPrincipal u) => 1;
            public string? ResolvePlatformUserId(ClaimsPrincipal u) => u.FindFirstValue(ClaimTypes.NameIdentifier);
        }

        private sealed class FakeLookups : IKonnetLookupService
        {
            public IReadOnlyCollection<string> Names => [];
            public Task<List<LookupItem>?> Get(string name, KonnetCaller caller, CancellationToken ct = default) => Task.FromResult<List<LookupItem>?>(null);
        }

        private static async Task<(IActionResult? result, bool ranNext, string body)> Run(string method, string path, string? json, string? role, string? org = "1")
        {
            var http = new DefaultHttpContext();
            http.Request.Method = method;
            http.Request.Path = path;
            if (json is not null)
            {
                http.Request.ContentType = "application/json";
                http.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(json));
            }
            var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, "u1") };
            if (role is not null) claims.Add(new(ClaimTypes.Role, role));
            if (org is not null) claims.Add(new("org_id", org));
            http.User = new ClaimsPrincipal(new ClaimsIdentity(claims, "test"));

            var ctx = new ResourceExecutingContext(new ActionContext(http, new RouteData(), new ActionDescriptor()), [], []);
            var filter = new WriteGuardFilter(new FakeStore(Snapshot()), new FakeContext(), new FakeLookups(), new ConfigurationBuilder().Build(), NullLogger<WriteGuardFilter>.Instance);
            var ran = false;
            await filter.OnResourceExecutionAsync(ctx, () =>
            {
                ran = true;
                return Task.FromResult(new ResourceExecutedContext(ctx, []));
            });
            string seen = string.Empty;
            if (ran) { http.Request.Body.Position = 0; seen = await new StreamReader(http.Request.Body).ReadToEndAsync(); }
            return (ctx.Result, ran, seen);
        }

        private static (int status, ProblemDetails pd) Problem(IActionResult? r) => r is ObjectResult { Value: ProblemDetails pd } o ? (o.StatusCode ?? 0, pd) : (0, null!);

        [Fact]
        public async Task FieldPartner_posting_a_task_gets_403()
        {
            var (result, ran, _) = await Run("POST", "/api/product/partnertask", "{\"Title\":\"x\"}", "FieldPartner");
            Assert.False(ran);
            Assert.Equal(403, Problem(result).status);
        }

        [Fact]
        public async Task Admin_with_a_valid_body_passes_and_identity_ids_are_stripped()
        {
            var (result, ran, body) = await Run("POST", "/api/product/partnertask",
                "{\"Title\":\"Check\",\"Latitude\":12.5,\"organizationId\":99,\"createdBy\":\"x\"}", "Admin");
            Assert.True(ran);
            Assert.Null(result);
            var o = JsonNode.Parse(body)!.AsObject();
            Assert.False(o.ContainsKey("organizationId"));
            Assert.False(o.ContainsKey("createdBy"));
            Assert.Equal("Check", (string?)o["Title"]);
        }

        [Fact]
        public async Task Missing_required_field_gets_400_naming_it()
        {
            var (result, ran, _) = await Run("POST", "/api/product/partnertask", "{\"Latitude\":1}", "Admin");
            Assert.False(ran);
            var (status, pd) = Problem(result);
            Assert.Equal(400, status);
            var errors = Assert.IsType<ValidationProblemDetails>(pd).Errors;
            Assert.Contains("Title", errors.Keys);
            Assert.Equal("Enter title", errors["Title"][0]);
        }

        [Fact]
        public async Task Text_in_a_number_field_gets_400_naming_it()
        {
            var (result, _, _) = await Run("POST", "/api/product/partnertask", "{\"Title\":\"a\",\"Latitude\":\"abc\"}", "Admin");
            var errors = Assert.IsType<ValidationProblemDetails>(Problem(result).pd).Errors;
            Assert.Contains("Latitude", errors.Keys);
        }

        [Fact]
        public async Task Rules_json_limits_apply()
        {
            var (result, _, _) = await Run("POST", "/api/product/partnertask", "{\"Title\":\"this title is too long\",\"Latitude\":120}", "Admin");
            var errors = Assert.IsType<ValidationProblemDetails>(Problem(result).pd).Errors;
            Assert.Contains("Title", errors.Keys);
            Assert.Contains("Latitude", errors.Keys);
        }

        [Fact]
        public async Task Hidden_field_is_not_required_but_shown_one_is()
        {
            var hidden = await Run("POST", "/api/product/partnertask", "{\"Title\":\"a\",\"TaskType\":\"Cleaning\"}", "Admin");
            Assert.True(hidden.ranNext);
            var shown = await Run("POST", "/api/product/partnertask", "{\"Title\":\"a\",\"TaskType\":\"Visit\"}", "Admin");
            Assert.Contains("Address", Assert.IsType<ValidationProblemDetails>(Problem(shown.result).pd).Errors.Keys);
        }

        [Fact]
        public async Task Field_partner_may_use_the_row_action_on_a_page_they_can_open()
        {
            var (result, ran, _) = await Run("PATCH", "/api/product/partnertask/7/status", "{\"status\":\"Completed\"}", "FieldPartner");
            Assert.True(ran);
            Assert.Null(result);
        }

        [Fact]
        public async Task Token_without_organization_is_refused_and_unsigned_is_401()
        {
            var (result, ran, _) = await Run("POST", "/api/product/partnertask", "{}", "Admin", org: null);
            Assert.False(ran);
            Assert.Equal(403, Problem(result).status);

            var http = new DefaultHttpContext();
            http.Request.Method = "POST"; http.Request.Path = "/api/product/partnertask";
            var ctx = new ResourceExecutingContext(new ActionContext(http, new RouteData(), new ActionDescriptor()), [], []);
            var filter = new WriteGuardFilter(new FakeStore(Snapshot()), new FakeContext(), new FakeLookups(), new ConfigurationBuilder().Build(), NullLogger<WriteGuardFilter>.Instance);
            await filter.OnResourceExecutionAsync(ctx, () => Task.FromResult(new ResourceExecutedContext(ctx, [])));
            Assert.IsType<UnauthorizedResult>(ctx.Result);
        }

        [Fact]
        public async Task Reads_and_unmatched_writes_are_not_blocked()
        {
            Assert.True((await Run("GET", "/api/product/partnertask/mine", null, "FieldPartner")).ranNext);
            Assert.True((await Run("POST", "/api/product/files", null, "FieldPartner")).ranNext);
        }

        [Fact]
        public void Condition_evaluator_handles_the_web_syntax()
        {
            var v = JsonNode.Parse("{\"A\":\"x\",\"N\":5}")!.AsObject();
            Assert.True(ConditionEvaluator.Evaluate("{{Fields.A}} == 'x' && {{Fields.N}} > 3", v));
            Assert.False(ConditionEvaluator.Evaluate("not ({{Fields.A}} == 'x')", v));
            Assert.True(ConditionEvaluator.Evaluate("{{Fields.A}} != 'y' or false", v));
            Assert.Null(ConditionEvaluator.Evaluate("{{Session.Role}} == 'x'", v));
            Assert.True(ConditionEvaluator.Evaluate(null, v));
        }
    }
}
