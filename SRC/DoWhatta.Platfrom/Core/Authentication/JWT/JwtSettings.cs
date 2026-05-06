using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DoWhatta.Platform.Core.Authentication.JWT
{
    public class JwtSettings
    {
        public static readonly string SectionName = "JwtSettings";

        public string Issuer { get; init; } = string.Empty;
        public string Audience { get; init; } = string.Empty;
        public string SecretKey { get; init; } = string.Empty;
        public int  AccessTokenLifetime { get; init; }
        public int  RefreshTokenLifetime { get; init; }

       
    }
}
