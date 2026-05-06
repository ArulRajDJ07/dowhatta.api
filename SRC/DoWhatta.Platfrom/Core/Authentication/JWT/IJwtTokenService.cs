using DoWhatta.Platform.Core.DependencyInjection;
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace DoWhatta.Platform.Core.Authentication.JWT
{
   public interface IJwtTokenService  : IscopedService
    {
        JwtSecurityToken CreateToken(List<Claim> claims);
        string CreateTokenString(List<Claim> claims);
        string GenerateRefreshToken();
        ClaimsPrincipal? GetPrincipalFromExpiredToken(string? token);
    }
}


