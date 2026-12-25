using System.Net;
using System.Reflection;
using System.Security.Claims;
using DoWhatta.API.Mcp;
using DoWhatta.API.Security;
using DoWhatta.Platform.Core.Authentication.JWT;
using DoWhatta.Platform.Core.Security;
using DoWhatta.Platform.Core.Settings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Client;
using Xunit;

namespace DoWhatta.API.Platform.Tests
{
    /// <summary>
    /// Runs the API's REAL authentication and authorization registration (AddDowhattaAuthentication with its policy provider, then
    /// AddStudioBuilderPolicy, in the order Program.cs uses) with real JWTs signed by the real token service, and maps one stand-in endpoint for every
    /// real controller action carrying that action's real [Authorize] / [AllowAnonymous] attributes. The earlier tests used a host with the default policy
    /// provider and so missed that the real one answers "policy not found" (500) for any name outside the AuthenticationType enum.
    /// </summary>
    public class RealAuthSetupTests
    {
        private const string Key = "a-test-signing-key-that-is-long-enough-for-hmac-sha256-0123456789";

        private sealed class Host : IAsyncDisposable
        {
            public WebApplication App = default!;
            public string Url = "";
            public readonly HttpClient Http = new();
            private readonly JwtTokenService _jwt;

            public Host(IConfiguration c) => _jwt = new JwtTokenService(Options.Create(c.GetSection("AppSettings:JwtSettings").Get<JwtSettings>()!));

            public static async Task<Host> Start(string? builderUserId = null)
            {
                var b = WebApplication.CreateBuilder();
                b.WebHost.UseUrls("http://127.0.0.1:0");
                b.Logging.ClearProviders();
                var settings = new Dictionary<string, string?>
                {
                    ["AppSettings:AuthenticationMode"] = "JwtBearer",
                    ["AppSettings:Configuration:ConnectionString"] = "unused",
                    ["AppSettings:Logging:IsEnabled"] = "false",
                    ["AppSettings:JwtSettings:Issuer"] = "test-issuer",
                    ["AppSettings:JwtSettings:Audience"] = "test-audience",
                    ["AppSettings:JwtSettings:SecretKey"] = Key,
                    ["AppSettings:JwtSettings:AccessTokenLifetime"] = "30",
                    ["AppSettings:JwtSettings:RefreshTokenLifetime"] = "60",
                    ["Mcp:Enabled"] = "true",
                };
                if (builderUserId is not null) settings["Studio:BuilderUserIds:0"] = builderUserId;
                b.Configuration.AddInMemoryCollection(settings);

                // The same two registrations, in the same order, as the API (AddPlatformServices calls AddDowhattaAuthentication; Program then adds the policy).
                b.Services.Configure<ApplicationSettings>(b.Configuration.GetSection("AppSettings"));
                b.Services.Configure<JwtSettings>(b.Configuration.GetSection("AppSettings:JwtSettings"));
                b.Services.AddDowhattaAuthentication(b.Configuration);
                b.Services.AddPlatformMcp(b.Configuration);
                b.Services.AddStudioBuilderPolicy();

                var app = b.Build();
                app.UseAuthentication();
                app.UseAuthorization();
                MapStandIns(app);
                app.MapPlatformMcp();
                await app.StartAsync();
                var host = new Host(b.Configuration) { App = app, Url = app.Urls.First() };
                return host;
            }

            public string Token(string role, string userId = "7") => _jwt.CreateTokenString(
                [new Claim(ClaimTypes.NameIdentifier, userId), new Claim(ClaimTypes.Role, role), new Claim("org_id", "1")]);

            public async Task<HttpStatusCode> Call(string method, string path, string? token = null)
            {
                using var req = new HttpRequestMessage(new HttpMethod(method), Url + path) { Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json") };
                if (token is not null) req.Headers.TryAddWithoutValidation("Authorization", "Bearer " + token);
                using var res = await Http.SendAsync(req);
                return res.StatusCode;
            }

            public async ValueTask DisposeAsync() { Http.Dispose(); await App.StopAsync(); await App.DisposeAsync(); }
        }

        /// <summary>One stand-in endpoint per real action: same route, method and authorization attributes, no database.</summary>
        private static void MapStandIns(WebApplication app)
        {
            var mapped = new HashSet<string>();
            foreach (var c in typeof(StudioBuilderPolicy).Assembly.GetTypes().Where(t => t is { IsClass: true, IsAbstract: false } && typeof(ControllerBase).IsAssignableFrom(t)))
            {
                var prefix = c.GetCustomAttribute<RouteAttribute>()?.Template?.Replace("[controller]", c.Name.Replace("Controller", "")) ?? "";
                var classAttrs = c.GetCustomAttributes(true).OfType<object>().Where(a => a is IAuthorizeData or IAllowAnonymous).ToArray();
                foreach (var m in c.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
                    foreach (var http in m.GetCustomAttributes<HttpMethodAttribute>())
                    {
                        var template = string.Join("/", new[] { prefix, http.Template }.Where(s => !string.IsNullOrEmpty(s)));
                        template = System.Text.RegularExpressions.Regex.Replace(template, @"\{([^}:?]+)(:[^}?]+)?(\?)?\}", "{$1$3}");
                        var method = http.HttpMethods.First();
                        if (!mapped.Add($"{method} {template.ToLowerInvariant()}")) continue;
                        var attrs = classAttrs.Concat(m.GetCustomAttributes(true).Where(a => a is IAuthorizeData or IAllowAnonymous)).ToArray();
                        app.MapMethods("/" + template, [method], () => Results.Ok()).WithMetadata(attrs);
                    }
            }
        }

        // ---- what a partner (or anyone) must still be able to do ----

        [Theory]
        [InlineData("POST", "/api/platform/user/AcquireToken")]       // password sign-in
        [InlineData("POST", "/api/platform/user/RefreshToken")]
        [InlineData("POST", "/api/platform/user/RevokeToken")]
        [InlineData("POST", "/api/platform/onboarding/otp/send")]     // OTP sign-in and onboarding
        [InlineData("POST", "/api/platform/onboarding/otp/verify")]
        [InlineData("GET", "/api/platform/licensemanagement/validate")]
        public async Task Sign_in_onboarding_and_the_license_check_work_without_any_role_and_without_a_token(string method, string path)
        {
            await using var host = await Host.Start();
            Assert.Equal(HttpStatusCode.OK, await host.Call(method, path));                                        // not signed in
            Assert.Equal(HttpStatusCode.OK, await host.Call(method, path, host.Token("FieldPartner")));            // a partner
        }

        // ---- what only builders may do ----

        [Theory]
        [InlineData("GET", "/api/platform/user")]
        [InlineData("POST", "/api/studio/publishing/publish/4")]
        [InlineData("GET", "/api/studio/products/4/drafts")]
        [InlineData("PUT", "/api/studio/products/4/pins/1")]
        public async Task A_Studio_endpoint_lets_a_builder_and_a_listed_admin_in_and_refuses_the_rest_with_403_not_500(string method, string path)
        {
            await using var host = await Host.Start(builderUserId: "1");
            Assert.Equal(HttpStatusCode.OK, await host.Call(method, path, host.Token("StudioBuilder", "9")));      // holds the role
            Assert.Equal(HttpStatusCode.OK, await host.Call(method, path, host.Token("Admin", "1")));              // listed Admin
            Assert.Equal(HttpStatusCode.Forbidden, await host.Call(method, path, host.Token("Admin", "2")));       // unlisted Admin
            Assert.Equal(HttpStatusCode.Forbidden, await host.Call(method, path, host.Token("FieldPartner", "3"))); // partner
            Assert.Equal(HttpStatusCode.Unauthorized, await host.Call(method, path));                              // not signed in
        }

        [Fact]
        public async Task The_mcp_endpoint_follows_the_same_rule_with_the_real_setup()
        {
            await using var host = await Host.Start(builderUserId: "1");
            Assert.Equal(HttpStatusCode.Forbidden, await host.Call("POST", "/mcp", host.Token("FieldPartner", "3")));
            Assert.Equal(HttpStatusCode.Forbidden, await host.Call("POST", "/mcp", host.Token("Admin", "2")));
            Assert.Equal(HttpStatusCode.Unauthorized, await host.Call("POST", "/mcp"));

            await using var listed = await McpClient.CreateAsync(new HttpClientTransport(new HttpClientTransportOptions
            {
                Endpoint = new Uri(host.Url + "/mcp"),
                AdditionalHeaders = new Dictionary<string, string> { ["Authorization"] = "Bearer " + host.Token("Admin", "1") }
            }));
            Assert.Equal(4, (await listed.ListToolsAsync()).Count);
        }

        [Fact]
        public async Task Every_real_action_is_covered_no_policy_is_ever_reported_missing()
        {
            // Any action that is not open must answer 401 / 403 (or 200 for a builder) with the real provider; a 500 is "policy not found".
            await using var host = await Host.Start();
            var failures = new List<string>();
            foreach (var ep in host.App.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>())
            {
                var method = ep.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods.FirstOrDefault();
                var path = "/" + System.Text.RegularExpressions.Regex.Replace(ep.RoutePattern.RawText ?? "", @"\{[^}]+\}", "1");
                if (method is null || path.StartsWith("/mcp")) continue;
                foreach (var token in new[] { null, host.Token("FieldPartner"), host.Token("StudioBuilder") })
                {
                    var status = await host.Call(method, path, token);
                    if ((int)status >= 500) failures.Add($"{method} {path} -> {(int)status}");
                }
            }
            Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
        }

        // ---- the provider itself: the other endpoints keep what they had ----

        [Fact]
        public async Task The_provider_keeps_its_default_fallback_and_enum_named_policies_and_now_finds_registered_ones()
        {
            await using var host = await Host.Start();
            var provider = host.App.Services.GetRequiredService<IAuthorizationPolicyProvider>();

            var def = await provider.GetDefaultPolicyAsync();
            Assert.Equal("JwtBearer", def.AuthenticationSchemes.FirstOrDefault() ?? "JwtBearer");    // as before: named after the authentication mode
            Assert.Contains(def.Requirements, r => r is Microsoft.AspNetCore.Authorization.Infrastructure.DenyAnonymousAuthorizationRequirement);
            Assert.Null(await provider.GetFallbackPolicyAsync());                                     // as before: no fallback

            var byEnum = await provider.GetPolicyAsync("JwtBearer");                                  // as before: enum names still map to the authenticated-user policy
            Assert.NotNull(byEnum);
            Assert.Contains(byEnum!.Requirements, r => r is Microsoft.AspNetCore.Authorization.Infrastructure.DenyAnonymousAuthorizationRequirement);

            Assert.NotNull(await provider.GetPolicyAsync(StudioBuilderPolicy.Name));                  // the fix: a registered policy is found
            Assert.Null(await provider.GetPolicyAsync("NoSuchPolicy"));                               // an unknown name is still null
        }
    }
}
