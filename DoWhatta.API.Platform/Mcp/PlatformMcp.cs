using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.Options;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace DoWhatta.API.Mcp
{
    /// <summary>Settings of the MCP endpoint of the Platform API (section "Mcp"). Off unless <see cref="Enabled"/> is true.</summary>
    public sealed class PlatformMcpOptions
    {
        public const string SectionName = "Mcp";
        public bool Enabled { get; set; }
        public string Path { get; set; } = "/mcp";
        /// <summary>Address the tools call this API on, with the caller's own token. Never taken from the request.</summary>
        public string? InternalBaseUrl { get; set; }
        public int ConfirmationMinutes { get; set; } = 5;
        public int MaxResponseChars { get; set; } = 20000;
        /// <summary>Products the agent may work on. Empty: any product the caller's token can reach through the Studio API.</summary>
        public List<int> AllowedProductIds { get; set; } = new();
    }

    /// <summary>One tool of the Platform agent. The set is fixed and small on purpose: drafts of metadata changes, and nothing that applies them.</summary>
    public sealed record PlatformMcpTool(string Name, string Description, string Method, string Path, string[] PathParams, string[] BodyParams,
        string[] QueryParams, bool Changes, JsonObject Schema);

    /// <summary>
    /// What an agent may do on the Platform API: read drafts, ask for a new draft, and check a draft. A draft changes nothing until a person
    /// approves it in Studio. NOT offered, by design: approve, reject, remove item, publish, pin or unpin a snapshot, code generation, and every
    /// other Studio write. Each call goes to the Studio API again with the caller's own token, so its authentication and rules apply.
    /// Creating a draft asks the AI builder (it costs a model call), so it is previewed and confirmed like any change.
    /// </summary>
    public sealed class PlatformMcpService(
        IOptions<PlatformMcpOptions> options,
        IHttpClientFactory httpClients,
        Microsoft.AspNetCore.Http.IHttpContextAccessor http,
        IDataProtectionProvider dataProtection,
        IServer server,
        ILogger<PlatformMcpService> logger)
    {
        public const string HttpClientName = "DoWhatta.Mcp";
        public const string ConfirmationArgument = "confirmationToken";
        private const string Drafts = "/api/studio/products/{productId}/drafts";
        private readonly PlatformMcpOptions _options = options.Value;

        public static readonly IReadOnlyList<PlatformMcpTool> Tools = new[]
        {
            new PlatformMcpTool("list_drafts", "Lists the drafts of metadata changes of a product, newest first, without their items. Changes nothing.",
                "GET", Drafts, ["productId"], [], ["status"], false,
                Schema(["productId"], ("productId", "integer", "The product."), ("status", "string", "Optional: only drafts in this status (Generating, Proposed, Applied, Rejected, Failed)."))),
            new PlatformMcpTool("get_draft", "Reads one draft with its items and validation. Changes nothing.",
                "GET", Drafts + "/{draftId}", ["productId", "draftId"], [], [], false,
                Schema(["productId", "draftId"], ("productId", "integer", "The product."), ("draftId", "integer", "The draft."))),
            new PlatformMcpTool("check_draft", "Checks a draft against the product as it is now (would it add publish errors?). Changes nothing.",
                "POST", Drafts + "/{draftId}/check", ["productId", "draftId"], [], [], false,
                Schema(["productId", "draftId"], ("productId", "integer", "The product."), ("draftId", "integer", "The draft."))),
            new PlatformMcpTool("create_draft", "Asks the AI builder to write a DRAFT of metadata changes (pages, fields, menus...) from a plain-words ask. A draft changes nothing: a person must approve it in Studio. Costs a model call and can take a minute, so preview and confirm first.",
                "POST", Drafts, ["productId"], ["ask"], [], true,
                Schema(["productId", "ask"], ("productId", "integer", "The product."), ("ask", "string", "What to change, in plain words (up to 4000 characters). Example: Add a site photo to partner tasks."),
                    (ConfirmationArgument, "string", "Leave out on the first call: the tool answers with a preview and a token. Show the preview to the user, and only after they agree call again with the same values and this token."))),
        };

        private static JsonObject Schema(string[] required, params (string Name, string Type, string Description)[] props)
        {
            var properties = new JsonObject();
            foreach (var (n, t, d) in props) properties[n] = new JsonObject { ["type"] = t, ["description"] = d };
            return new JsonObject
            {
                ["type"] = "object",
                ["properties"] = properties,
                ["required"] = new JsonArray(required.Select(r => (JsonNode)JsonValue.Create(r)!).ToArray()),
                ["additionalProperties"] = false
            };
        }

        public async Task<McpCallOutcome> CallAsync(ClaimsPrincipal user, string name, JsonObject args, CancellationToken ct)
        {
            var tool = Tools.FirstOrDefault(t => t.Name == name);
            if (tool is null) return Error($"There is no tool \"{name}\".");
            var token = args[ConfirmationArgument]?.ToString();
            args.Remove(ConfirmationArgument);

            var allowed = ((JsonObject)tool.Schema["properties"]!).Select(kv => kv.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
            allowed.Remove(ConfirmationArgument);
            var unknown = args.Select(kv => kv.Key).Where(k => !allowed.Contains(k)).ToList();
            if (unknown.Count > 0) return Error($"These values are not part of this tool: {string.Join(", ", unknown)}.");

            var path = tool.Path;
            foreach (var p in tool.PathParams)
            {
                if (!int.TryParse(args[p]?.ToString(), out var id) || id <= 0) return Error($"\"{p}\" must be a whole number.");
                if (p == "productId" && _options.AllowedProductIds.Count > 0 && !_options.AllowedProductIds.Contains(id))
                    return Error($"Product {id} is not open to the agent.");
                path = path.Replace("{" + p + "}", id.ToString());
            }
            var query = tool.QueryParams.Where(q => !string.IsNullOrWhiteSpace(args[q]?.ToString()))
                .Select(q => $"{q}={Uri.EscapeDataString(args[q]!.ToString())}").ToList();
            if (query.Count > 0) path += "?" + string.Join("&", query);

            JsonObject? body = null;
            if (tool.BodyParams.Length > 0)
            {
                body = new JsonObject();
                foreach (var b in tool.BodyParams)
                {
                    var text = args[b]?.ToString();
                    if (string.IsNullOrWhiteSpace(text)) return Error($"\"{b}\" is required.");
                    if (text.Length > 4000) return Error($"\"{b}\" is longer than 4000 characters.");
                    body[b] = text.Trim();
                }
            }
            else if (tool.Method == "POST") body = new JsonObject();

            if (tool.Changes)
            {
                var protector = dataProtection.CreateProtector("DoWhatta.Platform.Mcp.Confirmation.v1").ToTimeLimitedDataProtector();
                var fingerprint = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
                    $"{UserKey(user)}|{tool.Name}|{path}|{body!.ToJsonString()}")));
                if (string.IsNullOrEmpty(token))
                {
                    var expires = DateTimeOffset.UtcNow.AddMinutes(Math.Max(1, _options.ConfirmationMinutes));
                    return new McpCallOutcome(false, new JsonObject
                    {
                        ["status"] = "confirmation_required",
                        ["message"] = "NO DRAFT HAS BEEN CREATED YET. Tell the user what will be asked of the AI builder and ask if they want to go ahead. A draft changes nothing until a person approves it in Studio.",
                        ["action"] = $"{tool.Method} {path}",
                        ["values"] = body,
                        ["confirmationToken"] = protector.Protect(fingerprint, expires),
                        ["expiresAtUtc"] = expires.UtcDateTime.ToString("O"),
                        ["next"] = "Only after the user agrees, call create_draft again with exactly the same values and this confirmationToken."
                    }.ToJsonString());
                }
                try
                {
                    if (!string.Equals(protector.Unprotect(token), fingerprint, StringComparison.Ordinal))
                        return Error("The values changed since the preview. Preview again and ask the user to confirm.");
                }
                catch (CryptographicException) { return Error("The confirmation is expired or not valid. Preview again and ask the user to confirm."); }
            }

            return await Send(user, tool, path, body, ct);
        }

        private async Task<McpCallOutcome> Send(ClaimsPrincipal user, PlatformMcpTool tool, string path, JsonObject? body, CancellationToken ct)
        {
            var incoming = http.HttpContext;
            var authorization = incoming?.Request.Headers.Authorization.ToString();
            if (string.IsNullOrWhiteSpace(authorization)) return Error("The call carries no sign-in.");

            using var request = new HttpRequestMessage(new HttpMethod(tool.Method), new Uri(BaseAddress(), path));
            request.Headers.TryAddWithoutValidation("Authorization", authorization);
            var correlation = incoming!.Request.Headers["X-Correlation-Id"].ToString();
            request.Headers.TryAddWithoutValidation("X-Correlation-Id", string.IsNullOrWhiteSpace(correlation) ? incoming.TraceIdentifier : correlation);
            if (body is not null)
                request.Content = new StringContent(body.ToJsonString(), Encoding.UTF8, new System.Net.Http.Headers.MediaTypeHeaderValue("application/json"));

            using var response = await httpClients.CreateClient(HttpClientName).SendAsync(request, ct);
            var text = await response.Content.ReadAsStringAsync(ct);
            logger.LogInformation("MCP {Tool} by {User}: {Method} {Path} -> {Status}", tool.Name, UserKey(user), tool.Method, path, (int)response.StatusCode);
            if (text.Length > _options.MaxResponseChars)
                text = text[.._options.MaxResponseChars] + $"\n[Cut: longer than {_options.MaxResponseChars} characters.]";

            if (response.IsSuccessStatusCode) return new McpCallOutcome(false, tool.Changes
                ? new JsonObject { ["status"] = "done", ["httpStatus"] = (int)response.StatusCode, ["result"] = text }.ToJsonString() : text);
            return new McpCallOutcome(true, new JsonObject
            {
                ["status"] = "refused",
                ["httpStatus"] = (int)response.StatusCode,
                ["message"] = response.StatusCode switch
                {
                    System.Net.HttpStatusCode.Forbidden => "The user is not allowed to do this.",
                    System.Net.HttpStatusCode.Unauthorized => "The sign-in has expired. The user must sign in again.",
                    System.Net.HttpStatusCode.NotFound => "Not found.",
                    System.Net.HttpStatusCode.ServiceUnavailable => "The AI builder is not configured on this server (AiBuilder:ApiKey). Nothing was created.",
                    _ => "The request was not accepted. Nothing was changed."
                },
                ["details"] = text
            }.ToJsonString());
        }

        private Uri BaseAddress()
        {
            if (Uri.TryCreate(_options.InternalBaseUrl, UriKind.Absolute, out var configured)) return configured;
            var first = (server.Features.Get<IServerAddressesFeature>()?.Addresses ?? [])
                .OrderBy(a => a.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ? 0 : 1).FirstOrDefault()
                ?? throw new InvalidOperationException("Set Mcp:InternalBaseUrl: the address this API listens on is not known.");
            foreach (var any in new[] { "://*", "://+", "://0.0.0.0", "://[::]" }) first = first.Replace(any, "://localhost");
            return new Uri(first);
        }

        private static string UserKey(ClaimsPrincipal user) =>
            user.FindFirstValue("sub") ?? user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("uid") ?? user.Identity?.Name ?? "unknown";

        private static McpCallOutcome Error(string message) => new(true, new JsonObject { ["status"] = "error", ["message"] = message }.ToJsonString());
    }

    public sealed record McpCallOutcome(bool IsError, string Text);

    public static class PlatformMcpExtensions
    {
        public static IServiceCollection AddPlatformMcp(this IServiceCollection services, IConfiguration configuration)
        {
            services.Configure<PlatformMcpOptions>(configuration.GetSection(PlatformMcpOptions.SectionName));
            if (!configuration.GetSection(PlatformMcpOptions.SectionName).GetValue<bool>(nameof(PlatformMcpOptions.Enabled))) return services;

            services.AddHttpContextAccessor();
            services.AddDataProtection();
            services.AddHttpClient(PlatformMcpService.HttpClientName, c => c.Timeout = TimeSpan.FromMinutes(3));   // the AI builder can take a minute
            services.AddScoped<PlatformMcpService>();
            services.AddMcpServer(o => o.ServerInfo = new Implementation { Name = "dowhatta-platform", Version = "1.0.0" })
                .WithHttpTransport()
                .WithListToolsHandler((ctx, ct) => ValueTask.FromResult(new ListToolsResult
                {
                    Tools = PlatformMcpService.Tools.Select(t => new Tool
                    {
                        Name = t.Name,
                        Description = t.Description,
                        InputSchema = JsonSerializer.SerializeToElement(t.Schema),
                        Annotations = new ToolAnnotations { ReadOnlyHint = !t.Changes, DestructiveHint = false, OpenWorldHint = false }
                    }).ToList()
                }))
                .WithCallToolHandler(async (ctx, ct) =>
                {
                    var args = new JsonObject();
                    foreach (var kv in ctx.Params?.Arguments ?? new Dictionary<string, JsonElement>())
                        args[kv.Key] = JsonNode.Parse(kv.Value.GetRawText());
                    var result = await ctx.Services!.GetRequiredService<PlatformMcpService>().CallAsync(ctx.User!, ctx.Params!.Name, args, ct);
                    return new CallToolResult { IsError = result.IsError, Content = [new TextContentBlock { Text = result.Text }] };
                });
            return services;
        }

        public static WebApplication MapPlatformMcp(this WebApplication app)
        {
            var options = app.Services.GetRequiredService<IOptions<PlatformMcpOptions>>().Value;
            if (!options.Enabled) return app;
            app.MapMcp(options.Path).RequireAuthorization(DoWhatta.API.Security.StudioBuilderPolicy.Name);
            app.Logger.LogInformation("MCP endpoint is on at {Path}: draft tools only.", options.Path);
            return app;
        }
    }
}
