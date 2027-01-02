using DoWhatta.Platform.Core.Runtime.Abstractions;
using DoWhatta.Platform.DTO.Runtime.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoWhatta.API.Runtime
{
    /// <summary>
    /// The part of a product's snapshot a shell needs before anyone signs in: the pages with no role attached
    /// (sign-up and sign-in screens such as onboarding/role, onboarding/mobile and onboarding/otp), the menus that open
    /// them, and the product landing route. Anonymous. Pages that carry roles, entities and role permissions are left
    /// out; role keys, names and landing routes stay, so a role picker can show them.
    /// </summary>
    [Route("api/product/runtime/public")]
    [ApiController]
    [AllowAnonymous]
    public sealed class PublicRuntimeController(IApplicationContextSnapshotStore snapshots, Microsoft.Extensions.Options.IOptions<DoWhatta.Platform.Core.Runtime.Settings.RuntimeSettings> runtime) : ControllerBase
    {
        /// <param name="platform">Optional: "Portal" or "Mobile" keeps only that platform's menus.</param>
        [HttpGet("snapshot")]
        public async Task<ActionResult<ApplicationContextSnapshotDto>> GetPublicSnapshot(
            [FromQuery] long organizationId, [FromQuery] long productId, [FromQuery] string? platform, CancellationToken ct)
        {
            var snapshot = await snapshots.GetActiveSnapshot(organizationId, productId, ct);
            if (snapshot is null) return NotFound();
            return Ok(OpenPagesOnly(snapshot, platform, runtime.Value.ClosePagesWithoutRole));
        }

        /// <summary>A copy of the snapshot that keeps only what anyone may see. The cached snapshot is not changed.</summary>
        internal static ApplicationContextSnapshotDto OpenPagesOnly(ApplicationContextSnapshotDto s, string? platform, bool closePagesWithoutRole = false)
        {
            // Without roles the product filters nothing by role, so nothing counts as public: show no pages.
            // A product that closes pages without a role has no public pages: people sign in first.
            bool Open(PageDto p) => !closePagesWithoutRole && s.Roles.Count > 0 && p.AllowedRoles.Count == 0;

            var features = s.Features
                .Where(f => f.IsEnabled)
                .Select(f => new FeatureDto
                {
                    FeatureId = f.FeatureId,
                    Key = f.Key,
                    Name = f.Name,
                    IsEnabled = f.IsEnabled,
                    AllowedRoles = new List<string>(),
                    Pages = f.Pages.Where(Open).ToList()
                })
                .Where(f => f.Pages.Count > 0)
                .ToList();

            var pageKeys = features.SelectMany(f => f.Pages).Select(p => p.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var menus = s.Navigation.Items
                .Where(i => i.IsVisible && !string.IsNullOrWhiteSpace(i.PageKey) && pageKeys.Contains(i.PageKey!))
                .Where(i => string.IsNullOrWhiteSpace(platform) || string.IsNullOrWhiteSpace(i.Platform)
                            || string.Equals(i.Platform, platform, StringComparison.OrdinalIgnoreCase))
                .ToList();

            return new ApplicationContextSnapshotDto
            {
                SnapshotId = s.SnapshotId,
                Version = s.Version,
                PublishedAtUtc = s.PublishedAtUtc,
                OrganizationId = s.OrganizationId,
                ProductId = s.ProductId,
                ProductName = s.ProductName,
                ProductCode = s.ProductCode,
                ProductShortCode = s.ProductShortCode,
                IsActive = s.IsActive,
                IsImmutable = s.IsImmutable,
                RoutingPolicy = s.RoutingPolicy,
                LandingRoute = s.LandingRoute,
                AppSettings = s.AppSettings,
                Features = features,
                Navigation = new NavigationModelDto { Items = menus },
                Roles = s.Roles.Select(r => new RoleDto { RoleKey = r.RoleKey, Name = r.Name, LandingRoute = r.LandingRoute }).ToList(),
                Entities = new List<EntityDto>()
            };
        }
    }
}
