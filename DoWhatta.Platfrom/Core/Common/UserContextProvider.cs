using DoWhatta.Platform.Core.Authentication.JWT;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http.Headers;
using System.Security.Claims;

namespace DoWhatta.Platform.Core.Common
{
    public class UserContextProvider(IHttpContextAccessor contextAccessor, IJwtTokenService tokenService) : IUserContextProvider
    {       

        public Dictionary<string, StringValues> Headers
            => contextAccessor.HttpContext?.Request.Headers?.ToDictionary(h => h.Key, h => h.Value) ?? new();

        // Organization of the signed-in caller, from the "org_id" claim that the Platform login issues.
        public long? OrganizationId =>
            long.TryParse(contextAccessor.HttpContext?.User?.FindFirst("org_id")?.Value, out var orgId) ? orgId : null;

        public string? CorrelationId => contextAccessor.HttpContext?.TraceIdentifier;

        public UserIdentity? GetUserIdentity()
        {
            var headers = contextAccessor.HttpContext?.Request.Headers;
            if (headers is null || !headers.TryGetValue("Authorization", out var tokenStringValues))
                return null;

            if (!AuthenticationHeaderValue.TryParse(tokenStringValues, out var authHeader) || string.IsNullOrWhiteSpace(authHeader.Parameter))
                return null;

            var principalClaims = tokenService.GetPrincipalFromExpiredToken(authHeader.Parameter)?.Claims;
            if (principalClaims == null) return null;

            var userEmail = principalClaims.FirstOrDefault(t => t.Type == ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(principalClaims.FirstOrDefault(t => t.Type == ClaimTypes.GivenName)?.Value, out var userId))
                return null;

            return new UserIdentity(userId, userEmail);
        }
    }
}
