using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using DoWhatta.API.Product.Guard;
using DoWhatta.API.Product.Security;
using DoWhatta.Platform.Core.Runtime.Abstractions;
using DoWhatta.Platform.DTO.Runtime.Models;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.Options;

namespace DoWhatta.API.Product.Mcp
{
    /// <summary>What a tool call answers: text for the model and whether it is an error.</summary>
    public sealed record McpToolResult(bool IsError, string Text);

    /// <summary>Thrown when the endpoint cannot work at all (no product for this deployment, no published snapshot).</summary>
    public sealed class McpUnavailableException(string message) : Exception(message);

    /// <summary>
    /// The logic behind the MCP endpoint, kept apart from the protocol so it can be tested.
    ///  - Which tools exist: built from the product's active snapshot, for the caller's own roles.
    ///  - How a call runs: the endpoint is called again with the caller's own bearer token, so authentication, tenant scoping, the read and
    ///    write guards and the handlers' own rules all apply exactly as for the app. The agent can never do more than the signed-in user.
    ///  - Changes need confirmation: the first call only previews and returns a short-lived token that is bound to the user, the tool and the values;
    ///    the change is made only by a second call with that token and the same values.
    /// </summary>
    public sealed class McpToolService(
        IApplicationContextSnapshotStore snapshots,
        IProductContextResolver context,
        IOptions<McpOptions> options,
        IHttpClientFactory httpClients,
        Microsoft.AspNetCore.Http.IHttpContextAccessor http,
        IDataProtectionProvider dataProtection,
        IServer server,
        ILogger<McpToolService> logger)
    {
        public const string HttpClientName = "DoWhatta.Mcp";
        private static readonly ConcurrentDictionary<string, List<McpToolSpec>> Cache = new();
        private readonly McpOptions _options = options.Value;

        /// <summary>The tools the caller may use now. Throws <see cref="McpUnavailableException"/> when this deployment names no product.</summary>
        public async Task<List<McpToolSpec>> ListAsync(ClaimsPrincipal user, CancellationToken ct)
        {
            var (_, _, snapshot) = await Resolve(user, ct);
            var roles = user.FindAll(ClaimTypes.Role).Concat(user.FindAll("role")).Concat(user.FindAll("roles"))
                .Select(c => c.Value).Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase);
            var key = $"{snapshot.SnapshotId}|{string.Join(',', roles)}|{string.Join(',', _options.AllowedPages)}|{_options.IncludeOpenPages}";
            if (Cache.Count > 500) Cache.Clear();
            // Snapshots are immutable, so the tools of one snapshot and role set never change.
            return Cache.GetOrAdd(key, _ => McpToolCatalog.Build(snapshot, user, _options));
        }

        public async Task<McpToolResult> CallAsync(ClaimsPrincipal user, string toolName, JsonObject arguments, CancellationToken ct)
        {
            var tool = (await ListAsync(user, ct)).FirstOrDefault(t => string.Equals(t.Name, toolName, StringComparison.Ordinal));
            if (tool is null) return Error($"There is no tool \"{toolName}\" for you. List the tools again.");

            var token = arguments[McpToolCatalog.ConfirmationArgument]?.GetValue<string>();
            arguments.Remove(McpToolCatalog.ConfirmationArgument);

            var allowed = ((JsonObject)tool.InputSchema["properties"]!).Select(kv => kv.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var unknown = arguments.Select(kv => kv.Key).Where(k => !allowed.Contains(k)).ToList();
            if (unknown.Count > 0) return Error($"These values are not part of this tool: {string.Join(", ", unknown)}.");

            var pathValues = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var p in tool.PathParams) pathValues[p] = arguments[p]?.ToString() ?? "";
            var path = McpToolCatalog.FillPath(tool.PathTemplate, pathValues, out var pathError);
            if (path is null) return Error(pathError!);

            var body = new JsonObject();
            foreach (var kv in arguments.Where(kv => !tool.PathParams.Contains(kv.Key, StringComparer.OrdinalIgnoreCase)))
                body[kv.Key] = kv.Value?.DeepClone();

            if (!tool.IsWrite) return await Send(user, tool, path, null, ct);

            // A change: check the values first, then ask for confirmation, then send.
            var problems = FieldValidator.Validate(tool.Fields, body);
            if (problems.Count > 0)
                return new McpToolResult(true, Json(new JsonObject
                {
                    ["status"] = "needs_changes",
                    ["message"] = "Some values are missing or not valid. Ask the user for them. Nothing was changed.",
                    ["problems"] = JsonSerializer.SerializeToNode(problems)
                }));

            var protector = Protector();
            var fingerprint = Fingerprint(user, tool.Name, path, body);
            if (string.IsNullOrEmpty(token))
            {
                var expires = DateTimeOffset.UtcNow.AddMinutes(Math.Max(1, _options.ConfirmationMinutes));
                var issued = protector.Protect(fingerprint, expires);
                return new McpToolResult(false, Json(new JsonObject
                {
                    ["status"] = "confirmation_required",
                    ["message"] = tool.IsDelete
                        ? "NOTHING HAS BEEN DELETED YET. Tell the user exactly what will be deleted and ask if they want to go ahead."
                        : "NOTHING HAS BEEN SAVED YET. Show the user these values in plain words and ask if they want to go ahead.",
                    ["action"] = $"{tool.Method} {path}",
                    ["values"] = body,
                    ["confirmationToken"] = issued,
                    ["expiresAtUtc"] = expires.UtcDateTime.ToString("O"),
                    ["next"] = $"Only after the user agrees, call {tool.Name} again with exactly the same values and this confirmationToken."
                }));
            }

            try
            {
                if (!string.Equals(protector.Unprotect(token), fingerprint, StringComparison.Ordinal))
                    return Error("The values changed since the preview. Preview again and ask the user to confirm.");
            }
            catch (CryptographicException)
            {
                return Error("The confirmation is expired or not valid. Preview again and ask the user to confirm.");
            }
            return await Send(user, tool, path, body, ct);
        }

        private async Task<McpToolResult> Send(ClaimsPrincipal user, McpToolSpec tool, string path, JsonObject? body, CancellationToken ct)
        {
            var incoming = http.HttpContext;
            var authorization = incoming?.Request.Headers.Authorization.ToString();
            if (string.IsNullOrWhiteSpace(authorization)) return Error("The call carries no sign-in.");

            using var request = new HttpRequestMessage(new HttpMethod(tool.Method), new Uri(BaseAddress(), path));
            request.Headers.TryAddWithoutValidation("Authorization", authorization);
            var correlation = incoming!.Request.Headers["X-Correlation-Id"].ToString();
            request.Headers.TryAddWithoutValidation("X-Correlation-Id", string.IsNullOrWhiteSpace(correlation) ? incoming.TraceIdentifier : correlation);
            request.Headers.TryAddWithoutValidation("X-Called-By", "mcp");
            if (body is not null && tool.Method != "DELETE")
                request.Content = new StringContent(body.ToJsonString(), Encoding.UTF8, new MediaTypeHeaderValue("application/json"));

            using var response = await httpClients.CreateClient(HttpClientName).SendAsync(request, ct);
            var text = await response.Content.ReadAsStringAsync(ct);
            logger.LogInformation("MCP {Tool} by user {UserId} org {OrgId}: {Method} {Path} -> {Status}",
                tool.Name, context.ResolvePlatformUserId(user), context.ResolveOrganizationId(user), tool.Method, path, (int)response.StatusCode);

            if (text.Length > _options.MaxResponseChars)
                text = text[.._options.MaxResponseChars] + $"\n[Cut: the answer is longer than {_options.MaxResponseChars} characters. Ask for something narrower.]";

            if (!response.IsSuccessStatusCode)
                return new McpToolResult(true, Json(new JsonObject
                {
                    ["status"] = "refused",
                    ["httpStatus"] = (int)response.StatusCode,
                    ["message"] = response.StatusCode switch
                    {
                        System.Net.HttpStatusCode.Forbidden => "The user's role does not allow this.",
                        System.Net.HttpStatusCode.Unauthorized => "The sign-in has expired. The user must sign in again.",
                        System.Net.HttpStatusCode.NotFound => "Not found, or not the user's to see.",
                        System.Net.HttpStatusCode.BadRequest => "Some values were not accepted. Nothing was changed.",
                        _ => "The request failed. Nothing was changed."
                    },
                    ["details"] = text
                }));

            return new McpToolResult(false, tool.IsWrite
                ? Json(new JsonObject { ["status"] = "done", ["httpStatus"] = (int)response.StatusCode, ["result"] = text })
                : text);
        }

        private async Task<(long Org, long Product, ApplicationContextSnapshotDto Snapshot)> Resolve(ClaimsPrincipal user, CancellationToken ct)
        {
            var org = context.ResolveOrganizationId(user);
            if (org <= 0) throw new McpUnavailableException("Your sign-in has no organization.");
            // The write guard needs the product too, and does nothing without it. So does MCP: it refuses to work rather than run unguarded.
            var product = context.ResolveProductId(user);
            if (product <= 0)
                throw new McpUnavailableException("MCP is not available: this deployment does not name its product (set Runtime:DeploymentProductId), so the write guard could not run.");
            var snapshot = await snapshots.GetActiveSnapshot(org, product, ct);
            if (snapshot is null) throw new McpUnavailableException("There is no published version of this product for your organization.");
            return (org, product, snapshot);
        }

        private Uri BaseAddress()
        {
            if (Uri.TryCreate(_options.InternalBaseUrl, UriKind.Absolute, out var configured)) return configured;
            var addresses = server.Features.Get<IServerAddressesFeature>()?.Addresses ?? [];
            var first = addresses.OrderBy(a => a.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ? 0 : 1).FirstOrDefault()
                ?? throw new McpUnavailableException("Set Mcp:InternalBaseUrl: the address this API listens on is not known.");
            foreach (var any in new[] { "://*", "://+", "://0.0.0.0", "://[::]" }) first = first.Replace(any, "://localhost");
            return new Uri(first);
        }

        private ITimeLimitedDataProtector Protector() =>
            dataProtection.CreateProtector("DoWhatta.Product.Mcp.Confirmation.v1").ToTimeLimitedDataProtector();

        private string Fingerprint(ClaimsPrincipal user, string tool, string path, JsonObject body)
        {
            var text = $"{context.ResolveOrganizationId(user)}|{context.ResolvePlatformUserId(user)}|{tool}|{path}|{Canonical(body)}";
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
        }

        private static string Canonical(JsonNode? n) => n switch
        {
            JsonObject o => "{" + string.Join(",", o.OrderBy(kv => kv.Key, StringComparer.OrdinalIgnoreCase).Select(kv => $"{kv.Key.ToLowerInvariant()}:{Canonical(kv.Value)}")) + "}",
            JsonArray a => "[" + string.Join(",", a.Select(Canonical)) + "]",
            null => "null",
            _ => n.ToJsonString()
        };

        private static McpToolResult Error(string message) => new(true, Json(new JsonObject { ["status"] = "error", ["message"] = message }));
        private static string Json(JsonObject o) => o.ToJsonString(new JsonSerializerOptions { WriteIndented = false });
    }
}
