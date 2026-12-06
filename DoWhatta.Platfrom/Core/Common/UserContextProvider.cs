using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;

namespace DoWhatta.Platform.Core.Common
{
    public class UserContextProvider(IHttpContextAccessor contextAccessor) : IUserContextProvider
    {       

        public Dictionary<string, StringValues> Headers
            => contextAccessor.HttpContext?.Request.Headers?.ToDictionary(h => h.Key, h => h.Value) ?? new();

        // Organization of the signed-in caller, from the "org_id" claim that the Platform login issues.
        public long? OrganizationId =>
            long.TryParse(contextAccessor.HttpContext?.User?.FindFirst("org_id")?.Value, out var orgId) ? orgId : null;

        public string? CorrelationId => contextAccessor.HttpContext?.TraceIdentifier;

        /// <summary>
        /// The signed-in caller, from the authenticated principal (the token the JWT middleware already validated).
        /// The user id is the NameIdentifier claim the Platform login issues; null when the request is anonymous.
        /// </summary>
        public UserIdentity? GetUserIdentity()
        {
            var principal = contextAccessor.HttpContext?.User;
            if (principal?.Identity?.IsAuthenticated != true) return null;

            if (!int.TryParse(principal.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var userId))
                return null;

            var userEmail = principal.FindFirst(ClaimTypes.Email)?.Value;
            return new UserIdentity(userId, userEmail);
        }
    }
}
