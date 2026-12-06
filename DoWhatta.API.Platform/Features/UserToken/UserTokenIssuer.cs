using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.Platform.Core.Authentication.JWT;
using DoWhatta.Platform.Core.DependencyInjection;
using DoWhatta.Platform.DTO.Features.User.Models;
using DoWhatta.Platform.Entities;
using System.Security.Claims;

namespace DoWhatta.API.Features.UserToken
{
    public interface IUserTokenIssuer
    {
        /// <summary>Issues a token for a user who has already proved who they are (password or OTP).</summary>
        Task<TokenResponse> Issue(UserDetail user, string? email, long? phoneNumber, CancellationToken ct = default);
    }

    /// <summary>The claims every DoWhatta token carries, in one place for password and OTP sign-in.</summary>
    public sealed class UserTokenIssuer(IJwtTokenService jwt, IProductRoleRepository productRoles) : IUserTokenIssuer, IscopedService
    {
        public async Task<TokenResponse> Issue(UserDetail user, string? email, long? phoneNumber, CancellationToken ct = default)
        {
            List<Claim> claims = [];
            if (!string.IsNullOrWhiteSpace(email))
                claims.Add(new(ClaimTypes.Email, email));
            if (phoneNumber.HasValue)
                claims.Add(new(ClaimTypes.MobilePhone, phoneNumber.Value.ToString()));
            claims.Add(new(ClaimTypes.NameIdentifier, user.Id.ToString()));
            claims.Add(new(ClaimTypes.Role, user.RoleId.ToString()));
            // RoleId points at a ProductRole: also send its key, which the runtime matches against the snapshot's roles.
            if (user.RoleId > 0 && await productRoles.FindByIdAsync(user.RoleId, ct) is { } role)
                claims.Add(new(ClaimTypes.Role, role.RoleKey));
            // Product API reads the organization from this claim (Runtime:OrganizationIdClaimType, default "org_id").
            if (user.OrganizationID > 0)
                claims.Add(new("org_id", user.OrganizationID.ToString()));

            return new TokenResponse
            {
                Token = jwt.CreateTokenString(claims),
                RefreshToken = jwt.GenerateRefreshToken()
            };
        }
    }
}
