using DoWhatta.API.Product.Apps.Konnet.Features.Home;
using DoWhatta.Platform.Core.Runtime.Abstractions;
using DoWhatta.API.Product.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Collections.Concurrent;

namespace DoWhatta.API.Product.Guard
{
    /// <summary>
    /// Limits the "list everything" reads (GET .../GetAll) of the Product API to callers whose role may open a page that
    /// loads that list. The write guard skips reads, so without this any signed-in user could read every task,
    /// apartment or partner of the organization by calling the API directly.
    ///  - The rule comes from the published snapshot: a GetAll url that a page's WorkflowJson calls (callApi, GET) is open
    ///    to the roles that have page.{key}.view on that page.
    ///  - A list no page loads is refused (403), except to Admin.
    ///  - A product whose snapshot defines no roles (or has no snapshot) keeps today's behaviour: any signed-in user.
    /// Per-user endpoints (mine, listed, me, lookups) are not touched; they already scope to the caller.
    /// </summary>
    public sealed class ReadGuardFilter(
        IApplicationContextSnapshotStore snapshots,
        IProductContextResolver context,
        ILogger<ReadGuardFilter> logger) : IAsyncResourceFilter
    {
        private static readonly ConcurrentDictionary<string, List<EndpointRule>> RulesBySnapshot = new();

        public async Task OnResourceExecutionAsync(ResourceExecutingContext ctx, ResourceExecutionDelegate next)
        {
            var http = ctx.HttpContext;
            var path = http.Request.Path;
            if (!HttpMethods.IsGet(http.Request.Method)
                || !path.StartsWithSegments("/api/product", StringComparison.OrdinalIgnoreCase)
                || !(path.Value ?? string.Empty).TrimEnd('/').EndsWith("/GetAll", StringComparison.OrdinalIgnoreCase)
                || ctx.ActionDescriptor.EndpointMetadata.OfType<Microsoft.AspNetCore.Authorization.IAllowAnonymous>().Any()
                || http.User.Identity?.IsAuthenticated != true)
            { await next(); return; }

            var user = http.User;
            var orgId = context.ResolveOrganizationId(user);
            var productId = context.ResolveProductId(user);
            var snapshot = orgId > 0 && productId > 0 ? await snapshots.GetActiveSnapshot(orgId, productId, http.RequestAborted) : null;
            if (snapshot is null || snapshot.Roles.Count == 0) { await next(); return; }

            var rules = RulesBySnapshot.GetOrAdd(snapshot.SnapshotId, _ => EndpointRules.BuildReads(snapshot));
            var matches = EndpointRules.Match(rules, "GET", path.Value ?? string.Empty).ToList();
            var allowed = matches.Count > 0
                ? matches.Any(m => WriteGuardFilter.CanDo(snapshot, user, m))
                : KonnetCaller.From(user).IsAdmin;
            if (allowed) { await next(); return; }

            logger.LogInformation("Read {Path} refused: no page the caller's roles may open loads this list.", path);
            ctx.Result = new ObjectResult(new ProblemDetails
            {
                Status = 403, Title = "You don't have access to do that.",
                Detail = "Your role cannot see this list."
            }) { StatusCode = 403, ContentTypes = { "application/problem+json" } };
        }
    }
}
