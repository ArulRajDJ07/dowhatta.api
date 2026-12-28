using System.Security.Claims;
using DoWhatta.Platform.Core.Runtime.Abstractions;
using DoWhatta.Platform.Core.Runtime.Exceptions;
using DoWhatta.Platform.Core.Runtime.Settings;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace DoWhatta.Platform.Core.Runtime.Resolvers
{
    public sealed class RuntimeIdentityResolver : IRuntimeIdentityResolver
    {
        #region Fields

        private readonly IHttpContextAccessor _http;
        private readonly RuntimeSettings _settings;

        #endregion

        #region Ctor

        public RuntimeIdentityResolver(IHttpContextAccessor http, IOptions<RuntimeSettings> settings)
        {
            _http = http;
            _settings = settings.Value;
        }

        #endregion

        #region Identity

        public string GetUserId()
        {
            var user = RequireUser();
            var userId = user.FindFirstValue(_settings.UserIdClaimType) ?? user.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
                throw new SnapshotValidationException("Runtime identity is missing a user id claim.");
            return userId;
        }

        public string? GetDisplayName()
        {
            var user = RequireUser();
            // Tokens carry no name today, so a signed-in user is shown by email, then by mobile number, never as blank.
            return NonBlank(user.Identity?.Name) ?? NonBlank(user.FindFirstValue("name")) ?? NonBlank(user.FindFirstValue(ClaimTypes.Name))
                   ?? NonBlank(user.FindFirstValue(ClaimTypes.Email)) ?? NonBlank(user.FindFirstValue(ClaimTypes.MobilePhone));
        }

        private static string? NonBlank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;

        public long GetOrganizationIdOrThrow()
        {
            var user = RequireUser();

            var value = user.FindFirstValue(_settings.OrganizationIdClaimType) ?? user.FindFirstValue("organization_id");
            if (string.IsNullOrWhiteSpace(value))
                throw new SnapshotValidationException("Runtime identity is missing an organization id claim.");

            if (!long.TryParse(value, out var orgId) || orgId <= 0)
                throw new SnapshotValidationException("Runtime identity organization id claim is invalid.");

            return orgId;
        }

        public IReadOnlyCollection<string> GetRoleKeys()
        {
            var user = RequireUser();

            var roles = new List<string>();

            foreach (var c in user.FindAll(_settings.RoleClaimType))
                if (!string.IsNullOrWhiteSpace(c.Value)) roles.Add(c.Value);

            foreach (var c in user.FindAll(ClaimTypes.Role))
                if (!string.IsNullOrWhiteSpace(c.Value)) roles.Add(c.Value);

            return roles.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }

        private ClaimsPrincipal RequireUser()
        {
            var user = _http.HttpContext?.User;
            if (user is null || user.Identity?.IsAuthenticated != true)
                throw new SnapshotValidationException("User is not authenticated; runtime boot pipeline cannot start.");
            return user;
        }

        #endregion
    }
}
