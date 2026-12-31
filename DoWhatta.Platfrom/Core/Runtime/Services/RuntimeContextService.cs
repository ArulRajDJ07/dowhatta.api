using DoWhatta.Platform.DTO.Runtime.Metadata;
using DoWhatta.Platform.Core.Runtime.Abstractions;
using DoWhatta.Platform.Core.Runtime.Exceptions;
using DoWhatta.Platform.Core.Runtime.Settings;
using DoWhatta.Platform.DTO.Runtime.Models;
using Microsoft.Extensions.Options;

namespace DoWhatta.Platform.Core.Runtime.Services
{
    public sealed class RuntimeContextService : IRuntimeContextService
    {
        #region Fields

        private readonly IRuntimeIdentityResolver _identity;
        private readonly IApplicationContextSnapshotStore _snapshots;
        private readonly RuntimeSettings _settings;

        #endregion

        #region Ctor

        public RuntimeContextService(
            IRuntimeIdentityResolver identity,
            IApplicationContextSnapshotStore snapshots,
            IOptions<RuntimeSettings> settings)
        {
            _identity = identity;
            _snapshots = snapshots;
            _settings = settings.Value;
        }

        #endregion

        #region Build

        public Task<ApplicationRuntimeContextDto> BuildRuntimeContext(long? organizationId, long? productId, CancellationToken ct) =>
            BuildRuntimeContext(organizationId, productId, null, ct);

        public async Task<ApplicationRuntimeContextDto> BuildRuntimeContext(long? organizationId, long? productId, string? platform, CancellationToken ct)
        {
            #region 1 Identity Resolution

            var userId = _identity.GetUserId();
            var displayName = _identity.GetDisplayName();
            var roleKeys = _identity.GetRoleKeys();

            #endregion

            #region 2 Organization Context Resolution

            var orgId = organizationId ?? _identity.GetOrganizationIdOrThrow();
            if (orgId <= 0) throw new SnapshotValidationException("OrganizationId is invalid.");

            #endregion

            #region 3 Product Resolution (deployment-fixed)

            var resolvedProductId = ResolveProductId(productId);

            #endregion

            #region 4 Load ACTIVE ApplicationContextSnapshot

            var snapshot = await _snapshots.GetActiveSnapshot(orgId, resolvedProductId, ct);
            if (snapshot is null)
                throw new SnapshotNotFoundException($"No active ApplicationContextSnapshot exists for OrganizationId={orgId}, ProductId={resolvedProductId}.");

            #endregion

            #region 5 Policy Enforcement

            EnforceSnapshotPolicies(snapshot);

            #endregion

            #region 6 Feature Activation

            var access = RoleAccess.For(snapshot, roleKeys, _settings.ClosePagesWithoutRole);

            var enabledFeatures = snapshot.Features
                .Where(f => f.IsEnabled)
                .Where(access.CanSeeFeature)
                .ToList();
            var enabledFeatureKeys = enabledFeatures
                .Select(f => f.Key)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            #endregion

            #region 7 Role & Permission Resolution

            var permissions = ResolvePermissions(snapshot, roleKeys);
            if (access.Enforced && !_settings.ClosePagesWithoutRole) AddDerivedPermissions(permissions, enabledFeatures);

            #endregion

            #region 8 Navigation Projection

            var navItems = snapshot.Navigation.Items
                .Where(i => i.IsVisible)
                .Where(access.CanSeeMenu)
                .Where(i => string.IsNullOrWhiteSpace(platform)
                            || string.IsNullOrWhiteSpace(i.Platform)
                            || string.Equals(i.Platform, platform, StringComparison.OrdinalIgnoreCase))
                .OrderBy(i => i.DisplayOrder)
                .ToList();

            #endregion

            #region 9 Landing Resolution

            string landing;
            try
            {
                landing = ResolveRoleLanding(snapshot, navItems, platform, roleKeys, access)
                          ?? RoleFallbackLanding(snapshot, navItems, roleKeys)
                          ?? ResolveLanding(snapshot, navItems, platform);
            }
            catch (SnapshotValidationException) when (access.Enforced && !navItems.Any(i => !string.IsNullOrWhiteSpace(i.Route)))
            {
                // The platform has menus, but none the user's roles may open (menu groups with no page of their own may
                // remain, so "no menu with a route" is the test, not "no menu at all"), and there is no entry screen to show.
                throw new RuntimeAccessDeniedException(
                    $"Your role ({(roleKeys.Count == 0 ? "none" : string.Join(", ", roleKeys))}) has no pages on {(string.IsNullOrWhiteSpace(platform) ? "this product" : platform)}.");
            }

            #endregion

            #region 10 Application Shell Activation

            return new ApplicationRuntimeContextDto
            {
                SnapshotId = snapshot.SnapshotId,
                SnapshotVersion = snapshot.Version,
                RoutingPolicy = snapshot.RoutingPolicy,
                OrganizationContext = new OrganizationContextDto { OrganizationId = orgId },
                ProductContext = new ProductContextDto
                {
                    ProductId = resolvedProductId,
                    Name = snapshot.ProductName,
                    Code = snapshot.ProductCode,
                    ShortCode = snapshot.ProductShortCode
                },
                UserContext = new UserContextDto
                {
                    UserId = userId,
                    DisplayName = displayName,
                    RoleKeys = roleKeys.ToList()
                },
                FeatureSet = new FeatureSetDto { EnabledFeatureKeys = enabledFeatureKeys },
                PermissionModel = new PermissionModelDto { Permissions = permissions },
                NavigationModel = new NavigationModelDto { Items = navItems },
                ApplicationState = new ApplicationStateDto { LandingRoute = landing }
            };

            #endregion
        }

        #endregion

        #region Helpers

        private long ResolveProductId(long? productId)
        {
            var deploymentFixed = _settings.DeploymentProductId;
            if (deploymentFixed > 0)
            {
                if (productId.HasValue && productId.Value > 0 && productId.Value != deploymentFixed)
                    throw new SnapshotValidationException($"ProductId mismatch. Deployment is fixed to ProductId={deploymentFixed}.");
                return deploymentFixed;
            }

            if (!productId.HasValue || productId.Value <= 0)
                throw new SnapshotValidationException("ProductId is required (or set Runtime:DeploymentProductId).");

            return productId.Value;
        }

        private static void EnforceSnapshotPolicies(ApplicationContextSnapshotDto snapshot)
        {
            if (!snapshot.IsActive)
                throw new SnapshotValidationException("Snapshot is not active.");

            if (!snapshot.IsImmutable)
                throw new RuntimePolicyViolationException("Runtime cannot execute a non-immutable snapshot.");

            if (snapshot.RoutingPolicy.MutationAllowed)
                throw new RuntimePolicyViolationException("MutationAllowed must be false for runtime execution.");

            if (!"SnapshotOnly".Equals(snapshot.RoutingPolicy.AuthorizationMode, StringComparison.OrdinalIgnoreCase))
                throw new RuntimePolicyViolationException("AuthorizationMode must be SnapshotOnly.");

            if (!"Declared".Equals(snapshot.RoutingPolicy.NavigationMode, StringComparison.OrdinalIgnoreCase))
                throw new RuntimePolicyViolationException("NavigationMode must be Declared.");

            if (!"Explicit".Equals(snapshot.RoutingPolicy.FeatureActivation, StringComparison.OrdinalIgnoreCase))
                throw new RuntimePolicyViolationException("FeatureActivation must be Explicit.");
        }

        private static HashSet<string> ResolvePermissions(ApplicationContextSnapshotDto snapshot, IReadOnlyCollection<string> roleKeys)
        {
            var perms = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            var rolesInSnapshot = snapshot.Roles
                .ToDictionary(r => r.RoleKey, r => r, StringComparer.OrdinalIgnoreCase);

            foreach (var roleKey in roleKeys)
            {
                if (!rolesInSnapshot.TryGetValue(roleKey, out var role))
                    continue;
                foreach (var p in role.Permissions)
                {
                    if (!string.IsNullOrWhiteSpace(p)) perms.Add(p);
                }
            }

            return perms;
        }

        /// <summary>
        /// Permissions that follow from what the user can already see, so shells checking codes agree with the menus:
        /// <c>feature.{key}.view</c> for every feature the user sees (also when only some of its pages are theirs), and
        /// <c>page.{key}.view</c> / <c>page.{key}.edit</c> for pages with no role attached, which are open to everyone
        /// (onboarding). Pages that carry roles still need a role's own page permission.
        /// </summary>
        private static void AddDerivedPermissions(HashSet<string> perms, IEnumerable<FeatureDto> visibleFeatures)
        {
            foreach (var f in visibleFeatures)
            {
                perms.Add($"feature.{f.Key}.view");
                foreach (var p in f.Pages.Where(p => p.AllowedRoles.Count == 0))
                {
                    perms.Add($"page.{p.Key}.view");
                    perms.Add($"page.{p.Key}.edit");
                }
            }
        }

        /// <summary>
        /// What the signed-in user's roles may open. A snapshot without roles (published before roles existed, or a
        /// product that defines none) filters nothing. Otherwise a page with no allowed roles is open to everyone,
        /// and a page with allowed roles only to users holding one of them.
        /// </summary>
        private sealed class RoleAccess
        {
            private readonly bool _enforced;
            private readonly bool _closed;

            public bool Enforced => _enforced;
            private readonly HashSet<string> _userRoles;
            private readonly Dictionary<string, PageDto> _pages;
            private readonly Dictionary<string, FeatureDto> _features;

            private RoleAccess(ApplicationContextSnapshotDto snapshot, IReadOnlyCollection<string> roleKeys, bool closed)
            {
                _closed = closed;
                _enforced = closed || snapshot.Roles.Count > 0;
                _userRoles = new HashSet<string>(roleKeys, StringComparer.OrdinalIgnoreCase);
                _features = snapshot.Features
                    .GroupBy(f => f.Key, StringComparer.OrdinalIgnoreCase)
                    .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
                _pages = snapshot.Features.SelectMany(f => f.Pages)
                    .GroupBy(p => p.Key, StringComparer.OrdinalIgnoreCase)
                    .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
            }

            public static RoleAccess For(ApplicationContextSnapshotDto snapshot, IReadOnlyCollection<string> roleKeys, bool closed = false) => new(snapshot, roleKeys, closed);

            private bool Allowed(List<string> allowedRoles) =>
                !_enforced || (allowedRoles.Count == 0 ? !_closed : allowedRoles.Any(_userRoles.Contains));

            public bool CanSeePage(PageDto page) => Allowed(page.AllowedRoles);

            /// <summary>The page reached by <paramref name="route"/>, when the user may open it.</summary>
            public bool CanOpenRoute(string route) =>
                _pages.Values.Any(p => RouteMatches(p.Route, route) && CanSeePage(p));

            // A page route may carry parameters ("partner-tasks/{id}"); a plain route matches only itself, as before.
            private static bool RouteMatches(string? pageRoute, string route) =>
                string.Equals(pageRoute?.Trim('/'), route.Trim('/'), StringComparison.OrdinalIgnoreCase)
                || (pageRoute is not null && pageRoute.Contains('{')
                    && RouteTemplate.TryParse(pageRoute, out _) is { } t && t.Matches(route));

            /// <summary>Visible when the user holds the whole feature, or may open at least one of its pages.</summary>
            public bool CanSeeFeature(FeatureDto feature)
            {
                if (!_enforced) return true;
                if (feature.AllowedRoles.Count > 0 && feature.AllowedRoles.Any(_userRoles.Contains)) return true;
                return feature.Pages.Count == 0 ? feature.AllowedRoles.Count == 0 && !_closed : feature.Pages.Any(CanSeePage);
            }

            /// <summary>A menu linked to a page follows that page; one linked only to a feature follows the feature.</summary>
            public bool CanSeeMenu(NavigationItemDto item)
            {
                if (!_enforced) return true;
                if (!string.IsNullOrWhiteSpace(item.PageKey) && _pages.TryGetValue(item.PageKey, out var page)) return CanSeePage(page);
                if (!string.IsNullOrWhiteSpace(item.FeatureKey) && _features.TryGetValue(item.FeatureKey, out var feature)) return CanSeeFeature(feature);
                return !_closed;
            }
        }

        private const string MobilePlatform = "Mobile";

        /// <summary>
        /// The home page of the user's role: the first role the user holds (in the snapshot's role order) that has a
        /// landing route the user may open and that suits the platform by the same rule as the product landing route.
        /// Null when none applies, e.g. a new user with no role yet, who then gets the product landing route.
        /// </summary>
        private static string? ResolveRoleLanding(ApplicationContextSnapshotDto snapshot, List<NavigationItemDto> navItems,
            string? platform, IReadOnlyCollection<string> roleKeys, RoleAccess access)
        {
            var held = new HashSet<string>(roleKeys, StringComparer.OrdinalIgnoreCase);
            foreach (var role in snapshot.Roles.Where(r => held.Contains(r.RoleKey) && !string.IsNullOrWhiteSpace(r.LandingRoute)))
            {
                var route = role.LandingRoute!.Trim();
                if (!access.CanOpenRoute(route)) continue;
                if (SuitsPlatform(snapshot, navItems, platform, route)) return route;
            }
            return null;
        }

        /// <summary>
        /// For a user who holds a role of this product but whose role has no landing page on this platform (e.g. Admin on
        /// Mobile when the dashboard is a Portal menu): the product landing route when a menu of the platform leads there,
        /// otherwise the first menu page the user may open. Never the entry screen (onboarding), which is for users with no
        /// role yet. Null for a user with no role, or when there is no menu, so the usual landing rules apply.
        /// </summary>
        public static string? RoleFallbackLanding(ApplicationContextSnapshotDto snapshot, List<NavigationItemDto> navItems, IReadOnlyCollection<string> roleKeys)
        {
            var held = new HashSet<string>(roleKeys, StringComparer.OrdinalIgnoreCase);
            if (!snapshot.Roles.Any(r => held.Contains(r.RoleKey))) return null;

            var landing = snapshot.LandingRoute?.Trim('/');
            if (!string.IsNullOrWhiteSpace(landing)
                && navItems.FirstOrDefault(i => string.Equals(i.Route?.Trim('/'), landing, StringComparison.OrdinalIgnoreCase)) is { } hit)
                return hit.Route;
            return navItems.FirstOrDefault(i => !string.IsNullOrWhiteSpace(i.Route))?.Route;
        }

        private static bool SuitsPlatform(ApplicationContextSnapshotDto snapshot, List<NavigationItemDto> navItems, string? platform, string route)
        {
            bool Matches(NavigationItemDto i) => string.Equals(i.Route?.Trim('/'), route.Trim('/'), StringComparison.OrdinalIgnoreCase);
            if (string.IsNullOrWhiteSpace(platform)) return true;
            if (navItems.Any(Matches)) return true;
            return string.Equals(platform, MobilePlatform, StringComparison.OrdinalIgnoreCase) && !snapshot.Navigation.Items.Any(Matches);
        }

        private static string ResolveLanding(ApplicationContextSnapshotDto snapshot, List<NavigationItemDto> navItems, string? platform)
        {
            // The product landing route is used when:
            //  - no platform is asked for;
            //  - one of the asked platform's menus routes there; or
            //  - no menu on any platform routes there (an entry screen such as onboarding) and the mobile app asks.
            //    An entry screen belongs to the mobile app; the Portal opens on its own first menu instead.
            if (!string.IsNullOrWhiteSpace(snapshot.LandingRoute))
            {
                var landing = snapshot.LandingRoute!;
                bool Matches(NavigationItemDto i) => string.Equals(i.Route, landing, StringComparison.OrdinalIgnoreCase);

                if (string.IsNullOrWhiteSpace(platform)) return landing;
                if (navItems.Any(Matches)) return landing;
                if (string.Equals(platform, MobilePlatform, StringComparison.OrdinalIgnoreCase)
                    && !snapshot.Navigation.Items.Any(Matches))
                    return landing;
            }

            var firstRoutable = navItems.FirstOrDefault(i => !string.IsNullOrWhiteSpace(i.Route))?.Route;
            if (!string.IsNullOrWhiteSpace(firstRoutable)) return firstRoutable!;

            throw new SnapshotValidationException("LandingRoute is undefined and navigation has no routable items.");
        }

        #endregion
    }
}
