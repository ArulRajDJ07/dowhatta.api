using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DoWhatta.Platform.Core.Security
{
    #region Authentication Constants
    /// <summary>
    /// Contains authentication-related constant values used across the platform.
    /// </summary>
    public static class SecurityConstants
    {
        #region Authentication Types
       
        public const string AuthType = "AuthType";
        #endregion

        #region Azure Key Vault
     
        public const string AzureKeyVaultEndpoint = "AzureKeyValutEndPoints";
        #endregion

        #region Application Settings
       
        public const string AppSettings = "AppSettings";
        #endregion

        #region JWT & Azure AD Settings
       
        public const string JwtBearerAzureADSettings = "JwtBearerAzureADSettings";
        #endregion

        #region API Security Headers
       
        public const string ApiServiceKeyHeader = "X-Api-Key";
        public const string ApiAuthorizationHeader = "Authorization";
        #endregion
    }
    #endregion
}
