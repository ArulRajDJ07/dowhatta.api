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

            #region 6 Role & Permission Resolution

            var permissions = ResolvePermissions(snapshot, roleKeys);

            #endregion

            #region 7 Feature Activation

            var enabledFeatureKeys = snapshot.Features
                .Where(f => f.IsEnabled)
                .Select(f => f.Key)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            #endregion

            #region 8 Navigation Projection

            var navItems = snapshot.Navigation.Items
                .Where(i => i.IsVisible)
                .Where(i => string.IsNullOrWhiteSpace(platform)
                            || string.IsNullOrWhiteSpace(i.Platform)
                            || string.Equals(i.Platform, platform, StringComparison.OrdinalIgnoreCase))
                .OrderBy(i => i.DisplayOrder)
                .ToList();

            #endregion

            #region 9 Landing Resolution

            var landing = ResolveLanding(snapshot, navItems, platform);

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

        private const string MobilePlatform = "Mobile";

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
