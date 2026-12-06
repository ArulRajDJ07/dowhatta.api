using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.API.Features.User.Security;
using DoWhatta.API.Features.UserToken.Query;
using DoWhatta.Platform.Core.Authentication.JWT;
using DoWhatta.Platform.DTO.Features.User.Models;
using MediatR;
using System.Security.Claims;

namespace DoWhatta.API.Features.UserToken.Handler
{
    public class TokenQueryRequestHandler(IUserRepository userRepository, IJwtTokenService jwtTokenService, IUserPasswordService passwords, IProductRoleRepository productRoles) : IRequestHandler<TokenQuery, TokenResponse>
    {
        private readonly IUserRepository userRepository = userRepository;
        private readonly IJwtTokenService jwtTokenService = jwtTokenService;

        public async Task<TokenResponse> Handle(TokenQuery request, CancellationToken cancellationToken)
        {
            var userDetail = await userRepository.FindByLogin(request.Email, request.PhoneNumber);
            var check = userDetail is null || !userDetail.IsActive
                ? PasswordCheck.Failed
                : passwords.Verify(userDetail, request.Password);

            if (check != PasswordCheck.Failed)
            {
                // Plain-text (pre-hashing) or outdated hash: store a current hash now that the password is known.
                if (check == PasswordCheck.SuccessRehashNeeded)
                {
                    userDetail!.Password = passwords.Hash(userDetail, request.Password);
                    await userRepository.UpdateAsync(userDetail, cancellationToken);
                }

                List<Claim> claims = [];
                if (!string.IsNullOrWhiteSpace(request.Email))
                    claims.Add(new(ClaimTypes.Email, request.Email));
                if (request.PhoneNumber.HasValue)
                    claims.Add(new(ClaimTypes.MobilePhone, request.PhoneNumber.Value.ToString()));
                claims.Add(new(ClaimTypes.NameIdentifier, userDetail!.Id.ToString()));
                claims.Add(new(ClaimTypes.Role, userDetail.RoleId.ToString()));
                // RoleId points at a ProductRole: also send its key, which the runtime matches against the snapshot's roles.
                if (userDetail.RoleId > 0 && await productRoles.FindByIdAsync(userDetail.RoleId, cancellationToken) is { } role)
                    claims.Add(new(ClaimTypes.Role, role.RoleKey));
                // Product API reads the organization from this claim (Runtime:OrganizationIdClaimType, default "org_id").
                if (userDetail.OrganizationID > 0)
                    claims.Add(new("org_id", userDetail.OrganizationID.ToString()));

                var token = jwtTokenService.CreateTokenString(claims);
                var refreshToken = jwtTokenService.GenerateRefreshToken();
                //userDetail.RefreshToken = refreshToken;
                //userDetail.RefreshTokenExpireTime = DateTime.UtcNow.AddMinutes(_jwtBearerSettings.RefreshTokenValidityInMinutes);
                //await userRepository.UpdateAsync(userDetail);
                return new TokenResponse
                {
                    Token = token,
                    RefreshToken = refreshToken
                };
            }
            else
            {
                throw new UnauthorizedAccessException("Invalid username or password.");
            }
        }
    }
}
