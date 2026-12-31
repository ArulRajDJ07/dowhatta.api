using System.Collections.Concurrent;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using DoWhatta.API.Product.Apps.Konnet.Features.Home;
using DoWhatta.API.Product.Security;
using DoWhatta.Platform.Core.Runtime.Abstractions;
using DoWhatta.Platform.DTO.Runtime.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace DoWhatta.API.Product.Guard
{
    /// <summary>
    /// Runs before model binding on every write (POST, PUT, PATCH, DELETE) of the Product API and re-checks on the
    /// server what the app checks on screen:
    ///  1. a signed-in caller with an organization in the token (401 / 403);
    ///  2. identity ids in the body (organizationId, productId, userId...) are dropped: they come from the token only;
    ///  3. the role: the write must belong to a page of the active snapshot that the caller's roles may open (a save
    ///     needs page.{key}.edit, a row action page.{key}.view). Fails with 403;
    ///  4. the posted values against the page's published fields (400 with errors keyed by field).
    /// Another organization's records are hidden by the EF query filters, so they answer 404 in the handlers.
    /// A write that no published page declares (e.g. files) gets steps 1 and 2 only, unless WriteGuard:DenyUnmatched is on.
    /// </summary>
    public sealed class WriteGuardFilter(
        IApplicationContextSnapshotStore snapshots,
        IProductContextResolver context,
        IKonnetLookupService lookups,
        IConfiguration config,
        ILogger<WriteGuardFilter> logger) : IAsyncResourceFilter
    {
        private static readonly HashSet<string> Writes = new(StringComparer.OrdinalIgnoreCase) { "POST", "PUT", "PATCH", "DELETE" };
        private static readonly HashSet<string> IdentityKeys = new(StringComparer.OrdinalIgnoreCase)
            { "organizationId", "orgId", "productId", "userId", "platformUserId", "createdBy", "modifiedBy", "createdAt", "modifiedAt", "isDeleted" };
        private static readonly ConcurrentDictionary<string, List<EndpointRule>> RulesBySnapshot = new();

        public async Task OnResourceExecutionAsync(ResourceExecutingContext ctx, ResourceExecutionDelegate next)
        {
            var http = ctx.HttpContext;
            if (!Writes.Contains(http.Request.Method) || !http.Request.Path.StartsWithSegments("/api/product", StringComparison.OrdinalIgnoreCase)
                || http.Request.Path.StartsWithSegments("/api/product/chat", StringComparison.OrdinalIgnoreCase)   // the assistant's own endpoints write nothing; its saves go through guarded endpoints
                || ctx.ActionDescriptor.EndpointMetadata.OfType<Microsoft.AspNetCore.Authorization.IAllowAnonymous>().Any())
            { await next(); return; }

            var user = http.User;
            if (user.Identity?.IsAuthenticated != true) { ctx.Result = new UnauthorizedResult(); return; }

            var orgId = context.ResolveOrganizationId(user);
            if (orgId <= 0) { ctx.Result = Problem(403, "You don't have access to do that.", "Your sign-in has no organization."); return; }

            // Identity ids are never taken from the body.
            JsonObject? body = null;
            if (http.Request.ContentType?.Contains("json", StringComparison.OrdinalIgnoreCase) == true)
            {
                http.Request.EnableBuffering();
                try
                {
                    body = await JsonNode.ParseAsync(http.Request.Body, cancellationToken: http.RequestAborted) as JsonObject;
                }
                catch (JsonException)
                {
                    ctx.Result = Validation(new() { [""] = ["The request is not valid JSON"] });
                    return;
                }
                if (body is not null)
                {
                    foreach (var key in body.Select(kv => kv.Key).Where(IdentityKeys.Contains).ToList()) body.Remove(key);
                    var bytes = Encoding.UTF8.GetBytes(body.ToJsonString());
                    http.Request.Body = new MemoryStream(bytes);
                    http.Request.ContentLength = bytes.Length;
                }
            }

            var productId = context.ResolveProductId(user);
            var snapshot = productId > 0 ? await snapshots.GetActiveSnapshot(orgId, productId, http.RequestAborted) : null;
            var matches = new List<EndpointRule>();
            if (snapshot is not null)
            {
                var rules = RulesBySnapshot.GetOrAdd(snapshot.SnapshotId, _ => EndpointRules.Build(snapshot));
                matches = EndpointRules.Match(rules, http.Request.Method, http.Request.Path.Value ?? string.Empty).ToList();
            }

            if (matches.Count == 0)
            {
                if (config.GetValue<bool>("WriteGuard:DenyUnmatched"))
                    ctx.Result = Problem(403, "You don't have access to do that.", "No page allows this change.");
                else
                    logger.LogDebug("Write {Method} {Path} matches no published page; checked sign-in and tenant only.", http.Request.Method, http.Request.Path);
                if (ctx.Result is null) await next();
                return;
            }

            // Role: the caller may do it when any page that declares this write allows their roles.
            var allowed = matches.Where(m => CanDo(snapshot!, user, m, config.GetValue<bool>("Runtime:ClosePagesWithoutRole"))).ToList();
            if (allowed.Count == 0)
            {
                ctx.Result = Problem(403, "You don't have access to do that.", "Your role cannot make this change.");
                return;
            }

            // Validation: against the allowed save page that the body belongs to; row actions carry none.
            // Several pages can save to one endpoint (sign-up steps that each PATCH the same record), see ValidateSave.
            var (save, saveErrors) = ValidateSave(allowed, body);
            if (save is not null && body is not null)
            {
                var errors = saveErrors.ToDictionary(kv => kv.Key, kv => kv.Value, StringComparer.OrdinalIgnoreCase);
                await CheckLookups(save.Fields, body, KonnetCaller.From(user), errors, http.RequestAborted);
                if (errors.Count > 0) { ctx.Result = Validation(errors); return; }
            }
            else if (save is not null && body is null && http.Request.Method != "DELETE")
            {
                ctx.Result = Validation(new() { [""] = ["Send the values as a JSON object"] });
                return;
            }

            await next();
        }

        /// <summary>
        /// Checks a write body against the save pages that declare its endpoint. With one such page that page decides.
        /// When several pages share the endpoint (each sign-up step PATCHes the same record, and a combined step may
        /// declare the same fields as the single ones), the candidates are the pages the body names a field of, and the
        /// body is accepted when it satisfies any one of them in full. Every required field of that page is still
        /// required; a field a page does not declare is never waived. When no page passes, the answer is the errors of
        /// the closest page (fewest errors, then the most fields named, then declared first), so the user is told what
        /// that step still needs. A body that names no field of any page is checked against the first page.
        /// </summary>
        public static (EndpointRule? Page, Dictionary<string, List<string>> Errors) ValidateSave(IEnumerable<EndpointRule> allowed, JsonObject? body)
        {
            var saves = allowed.Where(m => m.IsSave && m.Fields.Count > 0).ToList();
            if (saves.Count == 0) return (null, new());
            if (body is null) return (saves[0], new());
            if (saves.Count == 1) return (saves[0], FieldValidator.Validate(saves[0].Fields, body));

            var keys = body.Select(kv => kv.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var candidates = saves
                .Select((page, order) => (page, order, named: page.Fields.Count(f => !string.IsNullOrWhiteSpace(f.EntityFieldName) && keys.Contains(f.EntityFieldName!))))
                .Where(c => c.named > 0)
                .ToList();
            if (candidates.Count == 0) return (saves[0], FieldValidator.Validate(saves[0].Fields, body));

            // A page can only vouch for a body that stays inside what it declares: fields that other sharing pages
            // declare (and it does not) can't ride along on its check.
            var declared = saves.SelectMany(m => m.Fields).Select(f => f.EntityFieldName).Where(n => !string.IsNullOrWhiteSpace(n)).ToHashSet(StringComparer.OrdinalIgnoreCase)!;
            bool Covers(EndpointRule page)
            {
                var own = page.Fields.Select(f => f.EntityFieldName).Where(n => !string.IsNullOrWhiteSpace(n)).ToHashSet(StringComparer.OrdinalIgnoreCase)!;
                return keys.All(k => own.Contains(k) || !declared.Contains(k));
            }

            var covering = candidates.Where(c => Covers(c.page))
                .Select(c => (c.page, c.order, c.named, errors: FieldValidator.Validate(c.page.Fields, body)))
                .OrderBy(c => c.errors.Count).ThenByDescending(c => c.named).ThenBy(c => c.order)
                .ToList();
            if (covering.Count > 0) return (covering[0].page, covering[0].errors);

            // The body mixes fields of different pages: a smallest set of pages that together name all of its shared
            // fields is chosen (most new fields first, then fewest errors, then declared first), and each must be satisfied.
            var uncovered = keys.Where(declared.Contains).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var merged = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            EndpointRule? first = null;
            while (uncovered.Count > 0)
            {
                var next = candidates
                    .Select(c => (c.page, c.order, gain: c.page.Fields.Count(f => !string.IsNullOrWhiteSpace(f.EntityFieldName) && uncovered.Contains(f.EntityFieldName!)),
                                  errors: FieldValidator.Validate(c.page.Fields, body)))
                    .Where(c => c.gain > 0)
                    .OrderByDescending(c => c.gain).ThenBy(c => c.errors.Count).ThenBy(c => c.order)
                    .FirstOrDefault();
                if (next.page is null) break;
                first ??= next.page;
                foreach (var (key, messages) in next.errors) merged.TryAdd(key, messages);
                uncovered.ExceptWith(next.page.Fields.Select(f => f.EntityFieldName!).Where(n => !string.IsNullOrWhiteSpace(n)));
            }
            return (first ?? candidates[0].page, merged);
        }

        /// <summary>Saves need edit on the page, row actions view. A page with no role attached is open to every signed-in user.</summary>
        internal static bool CanDo(ApplicationContextSnapshotDto snapshot, ClaimsPrincipal user, EndpointRule rule, bool closePagesWithoutRole = false)
        {
            var page = snapshot.Features.SelectMany(f => f.Pages).FirstOrDefault(p => string.Equals(p.Key, rule.PageKey, StringComparison.OrdinalIgnoreCase));
            if (page is null) return false;
            if (!closePagesWithoutRole && (snapshot.Roles.Count == 0 || page.AllowedRoles.Count == 0)) return true;

            var held = user.FindAll(ClaimTypes.Role).Concat(user.FindAll("role")).Concat(user.FindAll("roles"))
                .Select(c => c.Value).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var needed = $"page.{page.Key}.{(rule.IsSave ? "edit" : "view")}";
            return snapshot.Roles.Any(r => held.Contains(r.RoleKey) && r.Permissions.Contains(needed, StringComparer.OrdinalIgnoreCase));
        }

        /// <summary>A field that picks from a lookup (apartments, brands...) must name an id the caller may pick.</summary>
        private async Task CheckLookups(IEnumerable<FieldDto> fields, JsonObject body, KonnetCaller caller, Dictionary<string, List<string>> errors, CancellationToken ct)
        {
            foreach (var f in fields.Where(f => f.OptionsSource?.Lookup is { Length: > 0 } && !string.IsNullOrWhiteSpace(f.EntityFieldName)))
            {
                if (errors.ContainsKey(f.EntityFieldName!)) continue;
                var node = body.FirstOrDefault(kv => string.Equals(kv.Key, f.EntityFieldName, StringComparison.OrdinalIgnoreCase)).Value;
                var value = node?.ToString();
                if (string.IsNullOrWhiteSpace(value)) continue;
                var items = await lookups.Get(f.OptionsSource!.Lookup!, caller, ct);
                if (items is null) continue;
                if (!items.Any(i => string.Equals(i.Value?.ToString(), value, StringComparison.OrdinalIgnoreCase)))
                    errors[f.EntityFieldName!] = [$"Choose a valid {(f.Name ?? f.EntityFieldName!).ToLowerInvariant()}"];
            }
        }

        private static ObjectResult Problem(int status, string title, string? detail) =>
            new(new ProblemDetails { Status = status, Title = title, Detail = detail }) { StatusCode = status, ContentTypes = { "application/problem+json" } };

        private static ObjectResult Validation(Dictionary<string, List<string>> errors) =>
            new(new ValidationProblemDetails(errors.ToDictionary(kv => kv.Key, kv => kv.Value.ToArray()))
                { Status = 400, Title = "One or more validation errors occurred." })
            { StatusCode = 400, ContentTypes = { "application/problem+json" } };
    }
}
