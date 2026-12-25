using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using DoWhatta.API.Product.Mcp;
using DoWhatta.API.Product.Security;
using DoWhatta.Platform.Core.Runtime.Abstractions;
using DoWhatta.Platform.DTO.Runtime.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Xunit;

namespace DoWhatta.API.Product.Tests
{
    /// <summary>
    /// The MCP endpoint, end to end with the real MCP client: tools come from the snapshot and the caller's roles, a change needs a preview and a
    /// confirmation bound to the same values, and the call reaches the API with the caller's own token. The "API" behind it is a stand-in that
    /// records what it receives; the guards themselves are covered by GuardTests and ReadGuardTests.
    /// </summary>
    public class McpTests
    {
        private const string Save = "{\"mode\":\"internal\",\"url\":\"/api/product/apartments\",\"method\":\"POST\",\"editUrl\":\"/api/product/apartments/{id}\"}";
        private const string Reads = "{\"events\":{\"OnLoad\":[{\"action\":\"callApi\",\"url\":\"/api/product/partnertask/mine\",\"httpMethod\":\"GET\"}]}}";

        private static ApplicationContextSnapshotDto Snapshot() => new()
        {
            SnapshotId = "snap-1",
            Roles =
            {
                new RoleDto { RoleKey = "Admin", Permissions = { "page.apartments/add.edit", "page.apartments/add.view", "page.tasks.view", "page.tasks/add.edit", "page.tasks/add.view" } },
                new RoleDto { RoleKey = "FieldPartner", Permissions = { "page.apartments/add.edit", "page.apartments/add.view", "page.tasks.view" } },
                new RoleDto { RoleKey = "Viewer", Permissions = { "page.apartments/add.view", "page.tasks.view" } },
            },
            Features =
            {
                new FeatureDto { Key = "f", Pages =
                {
                    new PageDto { Key = "apartments/add", Name = "Add apartment", AllowedRoles = { "Admin", "FieldPartner", "Viewer" }, SaveConfigJson = Save,
                        Sections = { new SectionDto { Fields =
                        {
                            new FieldDto { EntityFieldName = "ApartmentName", Name = "Apartment name", FieldType = "TextBox", IsRequired = true, IsVisible = true,
                                           ValidationRulesJson = "{\"maxLength\":20}" },
                            new FieldDto { EntityFieldName = "City", Name = "City", FieldType = "DropDown", IsVisible = true,
                                           Options = new() { new FieldOptionDto { Value = "Chennai", Text = "Chennai" }, new FieldOptionDto { Value = "Pune", Text = "Pune" } } },
                            new FieldDto { EntityFieldName = "FieldPartnerID", Name = "Field partner", FieldType = "DropDown", IsVisible = true,
                                           OptionsSource = new FieldOptionsSourceDto { Lookup = "fieldpartners" } },
                            new FieldDto { EntityFieldName = "Photos", Name = "Photos", FieldType = "ImageUpload", IsVisible = true },
                        } } } },
                    new PageDto { Key = "tasks", Name = "My tasks", AllowedRoles = { "Admin", "FieldPartner", "Viewer" }, WorkflowJson = Reads },
                    new PageDto { Key = "tasks/add", Name = "Add task", AllowedRoles = { "Admin" },
                        SaveConfigJson = "{\"url\":\"/api/product/partnertask\",\"method\":\"POST\"}",
                        Sections = { new SectionDto { Fields = { new FieldDto { EntityFieldName = "Title", Name = "Title", FieldType = "TextBox", IsVisible = true } } } } },
                    new PageDto { Key = "profile", Name = "Profile", AllowedRoles = { }, SaveConfigJson = "{\"url\":\"/api/product/profile\",\"method\":\"PUT\"}" },
                } }
            }
        };

        private static ClaimsPrincipal User(string role) => new(new ClaimsIdentity(new[] { new Claim(ClaimTypes.Role, role) }, "t"));

        private sealed class FixedResolver(long product) : IProductContextResolver
        {
            public long ResolveOrganizationId(ClaimsPrincipal user) => 1;
            public long ResolveProductId(ClaimsPrincipal user) => product;
            public string? ResolvePlatformUserId(ClaimsPrincipal user) => user.FindFirstValue("uid") ?? "u1";
        }

        private sealed class Store(ApplicationContextSnapshotDto snapshot) : IApplicationContextSnapshotStore
        {
            public Task<ApplicationContextSnapshotDto?> GetActiveSnapshot(long organizationId, long productId, CancellationToken ct) => Task.FromResult<ApplicationContextSnapshotDto?>(snapshot);
            public Task<ApplicationContextSnapshotDto?> GetSnapshotById(string snapshotId, CancellationToken ct) => Task.FromResult<ApplicationContextSnapshotDto?>(snapshot);
        }

        /// <summary>"Bearer role:uid" signs in with that role and user id; anything else is not signed in.</summary>
        private sealed class TestAuth(IOptionsMonitor<AuthenticationSchemeOptions> o, ILoggerFactory l, UrlEncoder e) : AuthenticationHandler<AuthenticationSchemeOptions>(o, l, e)
        {
            protected override Task<AuthenticateResult> HandleAuthenticateAsync()
            {
                var h = Request.Headers.Authorization.ToString();
                if (!h.StartsWith("Bearer ")) return Task.FromResult(AuthenticateResult.NoResult());
                var parts = h["Bearer ".Length..].Split(':');
                var id = new ClaimsIdentity(new[] { new Claim(ClaimTypes.Role, parts[0]), new Claim("uid", parts.Length > 1 ? parts[1] : "u1") }, "Test");
                return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(id), "Test")));
            }
        }

        private sealed class Host : IAsyncDisposable
        {
            public WebApplication App = default!;
            public List<(string Method, string Path, string Auth, string Body)> Hits = new();
            public string Url = "";
            public int FailWith;

            public static async Task<Host> Start(long productId, bool enabled = true)
            {
                var host = new Host();
                var b = WebApplication.CreateBuilder();
                b.WebHost.UseUrls("http://127.0.0.1:0");
                b.Logging.ClearProviders();
                b.Configuration.AddInMemoryCollection(new Dictionary<string, string?> { ["Mcp:Enabled"] = enabled.ToString() });
                b.Services.AddAuthentication("Test").AddScheme<AuthenticationSchemeOptions, TestAuth>("Test", _ => { });
                b.Services.AddAuthorization();
                b.Services.AddSingleton<IProductContextResolver>(new FixedResolver(productId));
                b.Services.AddSingleton<IApplicationContextSnapshotStore>(new Store(Snapshot()));
                b.Services.AddProductMcp(b.Configuration);
                var app = b.Build();
                app.UseAuthentication();
                app.UseAuthorization();
                app.MapProductMcp();
                // The stand-in for the real API: it records what it is called with.
                app.Map("/api/product/{**rest}", async (HttpContext c) =>
                {
                    using var r = new StreamReader(c.Request.Body);
                    host.Hits.Add((c.Request.Method, c.Request.Path.Value!, c.Request.Headers.Authorization.ToString(), await r.ReadToEndAsync()));
                    if (host.FailWith > 0) return Results.StatusCode(host.FailWith);
                    return c.Request.Method == "GET" ? Results.Json(new[] { new { id = 7, title = "Visit" } }) : Results.Json(new { id = 42 }, statusCode: 201);
                });
                await app.StartAsync();
                host.App = app;
                host.Url = app.Urls.First();
                return host;
            }

            public Task<McpClient> Client(string token) => McpClient.CreateAsync(new HttpClientTransport(new HttpClientTransportOptions
            {
                Endpoint = new Uri(Url + "/mcp"),
                AdditionalHeaders = new Dictionary<string, string> { ["Authorization"] = "Bearer " + token }
            }));

            public async ValueTask DisposeAsync() { await App.StopAsync(); await App.DisposeAsync(); }
        }

        private static JsonObject Text(CallToolResult r) => (JsonObject)JsonNode.Parse(((TextContentBlock)r.Content[0]).Text)!;

        // ---- tools come from the snapshot and the caller's roles ----

        [Fact]
        public void A_field_partner_gets_the_apartment_save_and_the_task_read_but_not_the_admin_task_save_or_open_pages()
        {
            var tools = McpToolCatalog.Build(Snapshot(), User("FieldPartner"), new McpOptions());
            var names = tools.Select(t => $"{t.Method} {t.PathTemplate}").ToList();
            Assert.Contains("POST /api/product/apartments", names);
            Assert.Contains("PUT /api/product/apartments/{id}", names);
            Assert.Contains("GET /api/product/partnertask/mine", names);
            Assert.DoesNotContain("POST /api/product/partnertask", names);   // Admin only
            Assert.DoesNotContain("PUT /api/product/profile", names);        // no role on the page: not offered unless Mcp:IncludeOpenPages
            Assert.Contains(tools, t => t.Name == "lookup_options");
        }

        [Fact]
        public void A_role_that_can_only_view_gets_no_save_tool()
        {
            var tools = McpToolCatalog.Build(Snapshot(), User("Viewer"), new McpOptions());
            Assert.DoesNotContain(tools, t => t.IsWrite);
            Assert.Contains(tools, t => t.Kind == McpToolKind.Read);
        }

        [Fact]
        public void Open_pages_and_the_allowed_pages_setting_are_respected()
        {
            Assert.Contains(McpToolCatalog.Build(Snapshot(), User("FieldPartner"), new McpOptions { IncludeOpenPages = true }), t => t.PathTemplate == "/api/product/profile");
            var only = McpToolCatalog.Build(Snapshot(), User("Admin"), new McpOptions { AllowedPages = { "tasks/add" } });
            Assert.All(only.Where(t => t.Kind != McpToolKind.Lookup), t => Assert.Equal("tasks/add", t.PageKey));
        }

        [Fact]
        public void The_input_schema_follows_the_published_fields()
        {
            var save = McpToolCatalog.Build(Snapshot(), User("FieldPartner"), new McpOptions()).Single(t => t.Method == "POST" && t.PageKey == "apartments/add");
            var props = (JsonObject)save.InputSchema["properties"]!;
            Assert.Contains("ApartmentName", save.InputSchema["required"]!.AsArray().Select(n => n!.ToString()));
            Assert.Equal(new[] { "Chennai", "Pune" }, props["City"]!["enum"]!.AsArray().Select(n => n!.ToString()));
            Assert.Contains("lookup_options", props["FieldPartnerID"]!["description"]!.ToString());
            Assert.False(props.ContainsKey("Photos"));                       // uploads stay in the app
            Assert.True(props.ContainsKey(McpToolCatalog.ConfirmationArgument));
            Assert.False(props.ContainsKey("organizationId"));               // identity never comes from the model
        }

        [Theory]
        [InlineData("../admin")]
        [InlineData("1/2")]
        [InlineData("")]
        public void A_path_value_that_is_not_one_plain_id_is_refused(string value)
        {
            Assert.Null(McpToolCatalog.FillPath("/api/product/apartments/{id}", new Dictionary<string, string> { ["id"] = value }, out var error));
            Assert.NotNull(error);
        }

        // ---- the endpoint, with the real client ----

        [Fact]
        public async Task The_endpoint_is_not_mapped_unless_enabled()
        {
            await using var host = await Host.Start(1, enabled: false);
            using var http = new HttpClient();
            var res = await http.PostAsync(host.Url + "/mcp", new StringContent("{}", System.Text.Encoding.UTF8, "application/json"));
            Assert.Equal(System.Net.HttpStatusCode.NotFound, res.StatusCode);
        }

        [Fact]
        public async Task A_caller_who_is_not_signed_in_gets_401()
        {
            await using var host = await Host.Start(1);
            using var http = new HttpClient();
            var res = await http.PostAsync(host.Url + "/mcp", new StringContent("{}", System.Text.Encoding.UTF8, "application/json"));
            Assert.Equal(System.Net.HttpStatusCode.Unauthorized, res.StatusCode);
        }

        [Fact]
        public async Task It_refuses_to_work_when_the_deployment_names_no_product()
        {
            await using var host = await Host.Start(0);
            await using var client = await host.Client("FieldPartner");
            var ex = await Assert.ThrowsAnyAsync<Exception>(() => client.ListToolsAsync().AsTask());
            Assert.Contains("does not name its product", ex.Message);
            Assert.Empty(host.Hits);
        }

        [Fact]
        public async Task A_change_is_only_previewed_until_the_same_values_come_back_with_the_token()
        {
            await using var host = await Host.Start(1);
            await using var client = await host.Client("FieldPartner:u1");
            var save = (await client.ListToolsAsync()).Single(t => t.Name == "apartments_add_save");
            var values = new Dictionary<string, object?> { ["ApartmentName"] = "Lake View", ["City"] = "Pune" };

            var preview = Text(await client.CallToolAsync(save.Name, values));
            Assert.Equal("confirmation_required", preview["status"]!.ToString());
            Assert.Empty(host.Hits);                                         // nothing sent yet
            var token = preview["confirmationToken"]!.ToString();

            // Other values with the same token: refused, still nothing sent.
            var other = await client.CallToolAsync(save.Name, new Dictionary<string, object?> { ["ApartmentName"] = "Other", ["City"] = "Pune", ["confirmationToken"] = token });
            Assert.True(other.IsError);
            Assert.Empty(host.Hits);

            var done = Text(await client.CallToolAsync(save.Name, new Dictionary<string, object?>(values) { ["confirmationToken"] = token }));
            Assert.Equal("done", done["status"]!.ToString());
            var hit = Assert.Single(host.Hits);
            Assert.Equal(("POST", "/api/product/apartments"), (hit.Method, hit.Path));
            Assert.Equal("Bearer FieldPartner:u1", hit.Auth);                // the caller's own token, not a service token
            var sent = JsonNode.Parse(hit.Body)!.AsObject();
            Assert.Equal("Lake View", sent["ApartmentName"]!.ToString());
            Assert.False(sent.ContainsKey("confirmationToken"));
        }

        [Fact]
        public async Task A_token_from_one_user_does_not_work_for_another()
        {
            await using var host = await Host.Start(1);
            await using var first = await host.Client("FieldPartner:u1");
            await using var second = await host.Client("FieldPartner:u2");
            var values = new Dictionary<string, object?> { ["ApartmentName"] = "Lake View" };
            var token = Text(await first.CallToolAsync("apartments_add_save", values))["confirmationToken"]!.ToString();
            var res = await second.CallToolAsync("apartments_add_save", new Dictionary<string, object?>(values) { ["confirmationToken"] = token });
            Assert.True(res.IsError);
            Assert.Empty(host.Hits);
        }

        private static string Message(CallToolResult r) => Text(r)["message"]!.ToString();

        [Fact]
        public async Task A_confirmation_works_once_a_second_use_is_refused_and_nothing_is_sent_again()
        {
            await using var host = await Host.Start(1);
            await using var client = await host.Client("FieldPartner:u1");
            var values = new Dictionary<string, object?> { ["ApartmentName"] = "Lake View" };
            var token = Text(await client.CallToolAsync("apartments_add_save", values))["confirmationToken"]!.ToString();
            var confirm = new Dictionary<string, object?>(values) { ["confirmationToken"] = token };

            Assert.False((await client.CallToolAsync("apartments_add_save", confirm)).IsError);
            var again = await client.CallToolAsync("apartments_add_save", confirm);
            Assert.True(again.IsError);
            Assert.Contains("already used", Message(again));
            Assert.Contains("preview again", Message(again), StringComparison.OrdinalIgnoreCase);
            Assert.Single(host.Hits);
        }

        [Fact]
        public async Task Calls_at_the_same_moment_with_one_token_send_exactly_once()
        {
            await using var host = await Host.Start(1);
            await using var client = await host.Client("FieldPartner:u1");
            var values = new Dictionary<string, object?> { ["ApartmentName"] = "Lake View" };
            var token = Text(await client.CallToolAsync("apartments_add_save", values))["confirmationToken"]!.ToString();
            var confirm = new Dictionary<string, object?>(values) { ["confirmationToken"] = token };

            var results = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => client.CallToolAsync("apartments_add_save", confirm).AsTask()));
            Assert.Equal(1, results.Count(r => r.IsError != true));
            Assert.Single(host.Hits);
        }

        [Fact]
        public async Task A_failed_send_still_spends_the_token_because_the_outcome_is_not_known()
        {
            await using var host = await Host.Start(1);
            await using var client = await host.Client("FieldPartner:u1");
            var values = new Dictionary<string, object?> { ["ApartmentName"] = "Lake View" };
            var token = Text(await client.CallToolAsync("apartments_add_save", values))["confirmationToken"]!.ToString();
            var confirm = new Dictionary<string, object?>(values) { ["confirmationToken"] = token };

            host.FailWith = 500;
            Assert.True((await client.CallToolAsync("apartments_add_save", confirm)).IsError);
            host.FailWith = 0;
            var retry = await client.CallToolAsync("apartments_add_save", confirm);
            Assert.True(retry.IsError);
            Assert.Contains("already used", Message(retry));
            Assert.Single(host.Hits);                                        // only the failed attempt reached the API
        }

        [Fact]
        public async Task Wrong_values_or_another_sign_in_do_not_spend_the_token_and_say_why()
        {
            await using var host = await Host.Start(1);
            await using var mine = await host.Client("FieldPartner:u1");
            await using var theirs = await host.Client("FieldPartner:u2");
            var values = new Dictionary<string, object?> { ["ApartmentName"] = "Lake View" };
            var token = Text(await mine.CallToolAsync("apartments_add_save", values))["confirmationToken"]!.ToString();

            var other = await theirs.CallToolAsync("apartments_add_save", new Dictionary<string, object?>(values) { ["confirmationToken"] = token });
            Assert.Contains("another sign-in", Message(other));
            var changed = await mine.CallToolAsync("apartments_add_save", new Dictionary<string, object?> { ["ApartmentName"] = "Other", ["confirmationToken"] = token });
            Assert.Contains("values changed", Message(changed));
            Assert.Empty(host.Hits);

            // The owner can still confirm with the right values.
            Assert.False((await mine.CallToolAsync("apartments_add_save", new Dictionary<string, object?>(values) { ["confirmationToken"] = token })).IsError);
            Assert.Single(host.Hits);
        }

        [Fact]
        public async Task Invalid_values_get_no_token_and_nothing_is_sent()
        {
            await using var host = await Host.Start(1);
            await using var client = await host.Client("FieldPartner");
            var res = await client.CallToolAsync("apartments_add_save", new Dictionary<string, object?> { ["ApartmentName"] = new string('x', 30) });
            Assert.True(res.IsError);
            var body = Text(res);
            Assert.Equal("needs_changes", body["status"]!.ToString());
            Assert.Null(body["confirmationToken"]);
            Assert.Empty(host.Hits);
        }

        [Fact]
        public async Task A_value_the_page_does_not_have_is_refused_and_a_tool_of_another_role_is_unknown()
        {
            await using var host = await Host.Start(1);
            await using var client = await host.Client("FieldPartner");
            var extra = await client.CallToolAsync("apartments_add_save", new Dictionary<string, object?> { ["ApartmentName"] = "A", ["organizationId"] = 9 });
            Assert.True(extra.IsError);
            var adminOnly = await client.CallToolAsync("tasks_add_save", new Dictionary<string, object?> { ["Title"] = "x" });
            Assert.True(adminOnly.IsError);
            Assert.Empty(host.Hits);
        }

        [Fact]
        public async Task A_read_passes_straight_through_with_the_callers_token()
        {
            await using var host = await Host.Start(1);
            await using var client = await host.Client("FieldPartner:u5");
            var read = (await client.ListToolsAsync()).Single(t => t.Name == "tasks_read");
            Assert.True(read.ProtocolTool.Annotations?.ReadOnlyHint);
            var res = await client.CallToolAsync("tasks_read", new Dictionary<string, object?>());
            Assert.False(res.IsError);
            Assert.Contains("Visit", ((TextContentBlock)res.Content[0]).Text);
            var hit = Assert.Single(host.Hits);
            Assert.Equal(("GET", "/api/product/partnertask/mine", "Bearer FieldPartner:u5"), (hit.Method, hit.Path, hit.Auth));
        }
    }
}
