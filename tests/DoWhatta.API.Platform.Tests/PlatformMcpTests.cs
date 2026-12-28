using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json.Nodes;
using DoWhatta.API.Mcp;
using DoWhatta.API.Security;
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

namespace DoWhatta.API.Platform.Tests
{
    /// <summary>
    /// The Platform MCP endpoint with the real MCP client: only draft tools exist, a new draft is previewed and confirmed, and calls reach the
    /// Studio API with the caller's own token. The Studio API behind it is a stand-in that records what it receives.
    /// </summary>
    public class PlatformMcpTests
    {
        private sealed class TestAuth(IOptionsMonitor<AuthenticationSchemeOptions> o, ILoggerFactory l, UrlEncoder e) : AuthenticationHandler<AuthenticationSchemeOptions>(o, l, e)
        {
            protected override Task<AuthenticateResult> HandleAuthenticateAsync()
            {
                var h = Request.Headers.Authorization.ToString();
                if (!h.StartsWith("Bearer ")) return Task.FromResult(AuthenticateResult.NoResult());
                var token = h["Bearer ".Length..];
                // "partner-..." tokens are app users; everyone else is a Studio builder.
                // "admin-<id>" is a Konnet Admin with that user id: a builder only when the id is listed in Studio:BuilderUserIds.
                var role = token.StartsWith("partner") ? "FieldPartner" : token.StartsWith("admin-") ? "Admin" : "StudioBuilder";
                var claims = new List<Claim> { new("sub", token), new(ClaimTypes.Role, role) };
                if (token.StartsWith("admin-")) claims.Add(new Claim(ClaimTypes.NameIdentifier, token["admin-".Length..]));
                var id = new ClaimsIdentity(claims, "Test");
                return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(id), "Test")));
            }
        }

        private sealed class Host : IAsyncDisposable
        {
            public WebApplication App = default!;
            public List<(string Method, string PathAndQuery, string Auth, string Body)> Hits = new();
            public string Url = "";

            public static async Task<Host> Start(bool enabled = true, string? allowedProduct = null, string? builderUserId = null)
            {
                var host = new Host();
                var b = WebApplication.CreateBuilder();
                b.WebHost.UseUrls("http://127.0.0.1:0");
                b.Logging.ClearProviders();
                var settings = new Dictionary<string, string?> { ["Mcp:Enabled"] = enabled.ToString() };
                if (allowedProduct is not null) settings["Mcp:AllowedProductIds:0"] = allowedProduct;
                if (builderUserId is not null) settings["Studio:BuilderUserIds:0"] = builderUserId;
                b.Configuration.AddInMemoryCollection(settings);
                b.Services.AddAuthentication("Test").AddScheme<AuthenticationSchemeOptions, TestAuth>("Test", _ => { });
                b.Services.AddAuthorization();
                b.Services.AddStudioBuilderPolicy();
                b.Services.AddPlatformMcp(b.Configuration);
                var app = b.Build();
                app.UseAuthentication();
                app.UseAuthorization();
                app.MapPlatformMcp();
                app.Map("/api/studio/{**rest}", async (HttpContext c) =>
                {
                    using var r = new StreamReader(c.Request.Body);
                    host.Hits.Add((c.Request.Method, c.Request.Path.Value + c.Request.QueryString, c.Request.Headers.Authorization.ToString(), await r.ReadToEndAsync()));
                    return Results.Json(new { id = 3, status = "Proposed" });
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

        [Fact]
        public async Task Only_draft_tools_exist_and_nothing_can_approve_or_publish()
        {
            await using var host = await Host.Start();
            await using var client = await host.Client("u1");
            var names = (await client.ListToolsAsync()).Select(t => t.Name).Order().ToList();
            Assert.Equal(new[] { "check_draft", "create_draft", "get_draft", "list_drafts" }, names);
            Assert.DoesNotContain(names, n => n.Contains("approve") || n.Contains("publish") || n.Contains("pin") || n.Contains("reject"));

            // The SDK may answer an unknown tool with an error result or throw; either way nothing may reach the API.
            await Record.ExceptionAsync(() => client.CallToolAsync("approve_draft", new Dictionary<string, object?> { ["productId"] = 4, ["draftId"] = 1 }).AsTask());
            Assert.Empty(host.Hits);
        }

        [Fact]
        public async Task Not_mapped_unless_enabled_and_401_without_sign_in()
        {
            using var http = new HttpClient();
            await using (var off = await Host.Start(enabled: false))
                Assert.Equal(System.Net.HttpStatusCode.NotFound, (await http.PostAsync(off.Url + "/mcp", new StringContent("{}", System.Text.Encoding.UTF8, "application/json"))).StatusCode);
            await using var on = await Host.Start();
            Assert.Equal(System.Net.HttpStatusCode.Unauthorized, (await http.PostAsync(on.Url + "/mcp", new StringContent("{}", System.Text.Encoding.UTF8, "application/json"))).StatusCode);
        }

        [Fact]
        public async Task A_partner_token_cannot_use_the_endpoint()
        {
            await using var host = await Host.Start();
            using var http = new HttpClient();
            using var req = new HttpRequestMessage(HttpMethod.Post, host.Url + "/mcp") { Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json") };
            req.Headers.TryAddWithoutValidation("Authorization", "Bearer partner-1");
            Assert.Equal(System.Net.HttpStatusCode.Forbidden, (await http.SendAsync(req)).StatusCode);
            Assert.Empty(host.Hits);
        }

        [Fact]
        public async Task A_listed_Konnet_admin_can_use_the_endpoint_and_an_unlisted_one_cannot()
        {
            await using var host = await Host.Start(builderUserId: "5");
            await using var listed = await host.Client("admin-5");
            Assert.Equal(4, (await listed.ListToolsAsync()).Count);
            using var http = new HttpClient();
            using var req = new HttpRequestMessage(HttpMethod.Post, host.Url + "/mcp") { Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json") };
            req.Headers.TryAddWithoutValidation("Authorization", "Bearer admin-6");
            Assert.Equal(System.Net.HttpStatusCode.Forbidden, (await http.SendAsync(req)).StatusCode);
        }

        [Fact]
        public async Task Reads_pass_through_with_the_callers_token_and_the_status_filter()
        {
            await using var host = await Host.Start();
            await using var client = await host.Client("u9");
            var res = await client.CallToolAsync("list_drafts", new Dictionary<string, object?> { ["productId"] = 4, ["status"] = "Proposed" });
            Assert.False(res.IsError);
            var hit = Assert.Single(host.Hits);
            Assert.Equal(("GET", "/api/studio/products/4/drafts?status=Proposed", "Bearer u9"), (hit.Method, hit.PathAndQuery, hit.Auth));

            await client.CallToolAsync("check_draft", new Dictionary<string, object?> { ["productId"] = 4, ["draftId"] = 12 });
            Assert.Equal(("POST", "/api/studio/products/4/drafts/12/check"), (host.Hits[1].Method, host.Hits[1].PathAndQuery));
        }

        [Fact]
        public async Task A_new_draft_is_previewed_first_and_only_the_same_values_with_the_token_are_sent()
        {
            await using var host = await Host.Start();
            await using var client = await host.Client("u1");
            var values = new Dictionary<string, object?> { ["productId"] = 4, ["ask"] = "Add a site photo to partner tasks" };

            var preview = Text(await client.CallToolAsync("create_draft", values));
            Assert.Equal("confirmation_required", preview["status"]!.ToString());
            Assert.Empty(host.Hits);
            var token = preview["confirmationToken"]!.ToString();

            var changed = await client.CallToolAsync("create_draft", new Dictionary<string, object?> { ["productId"] = 4, ["ask"] = "Something else", ["confirmationToken"] = token });
            Assert.True(changed.IsError);
            Assert.Empty(host.Hits);

            var done = Text(await client.CallToolAsync("create_draft", new Dictionary<string, object?>(values) { ["confirmationToken"] = token }));
            Assert.Equal("done", done["status"]!.ToString());
            var hit = Assert.Single(host.Hits);
            Assert.Equal(("POST", "/api/studio/products/4/drafts", "Bearer u1"), (hit.Method, hit.PathAndQuery, hit.Auth));
            Assert.Equal("Add a site photo to partner tasks", JsonNode.Parse(hit.Body)!["ask"]!.ToString());
            Assert.Null(JsonNode.Parse(hit.Body)!["items"]);                  // the agent never writes items by hand
        }

        [Fact]
        public async Task A_draft_confirmation_works_once()
        {
            await using var host = await Host.Start();
            await using var client = await host.Client("u1");
            var values = new Dictionary<string, object?> { ["productId"] = 4, ["ask"] = "Add a site photo" };
            var token = Text(await client.CallToolAsync("create_draft", values))["confirmationToken"]!.ToString();
            var confirm = new Dictionary<string, object?>(values) { ["confirmationToken"] = token };

            var results = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => client.CallToolAsync("create_draft", confirm).AsTask()));
            Assert.Equal(1, results.Count(r => r.IsError != true));
            Assert.Single(host.Hits);
            var again = await client.CallToolAsync("create_draft", confirm);
            Assert.True(again.IsError);
            Assert.Contains("already used", Text(again)["message"]!.ToString());
        }

        [Fact]
        public async Task A_token_of_one_user_is_refused_for_another_and_ids_must_be_whole_numbers()
        {
            await using var host = await Host.Start();
            await using var a = await host.Client("u1");
            await using var b = await host.Client("u2");
            var values = new Dictionary<string, object?> { ["productId"] = 4, ["ask"] = "x" };
            var token = Text(await a.CallToolAsync("create_draft", values))["confirmationToken"]!.ToString();
            var other = await b.CallToolAsync("create_draft", new Dictionary<string, object?>(values) { ["confirmationToken"] = token });
            Assert.True(other.IsError);
            Assert.Contains("another sign-in", Text(other)["message"]!.ToString());
            Assert.True((await a.CallToolAsync("get_draft", new Dictionary<string, object?> { ["productId"] = "4/../x", ["draftId"] = 1 })).IsError);
            Assert.Empty(host.Hits);
        }

        [Fact]
        public async Task The_allowed_products_setting_limits_which_product_the_agent_can_reach()
        {
            await using var host = await Host.Start(allowedProduct: "4");
            await using var client = await host.Client("u1");
            Assert.True((await client.CallToolAsync("list_drafts", new Dictionary<string, object?> { ["productId"] = 5 })).IsError);
            Assert.Empty(host.Hits);
            Assert.False((await client.CallToolAsync("list_drafts", new Dictionary<string, object?> { ["productId"] = 4 })).IsError);
        }
    }
}
