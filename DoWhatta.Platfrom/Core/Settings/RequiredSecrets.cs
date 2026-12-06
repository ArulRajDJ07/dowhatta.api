using Microsoft.Extensions.Configuration;

namespace DoWhatta.Platform.Core.Settings
{
    /// <summary>
    /// Secrets are not kept in appsettings.json. They come from Azure Key Vault (set AzureKeyVaultEndPoints), from
    /// environment variables, or locally from dotnet user-secrets. This check stops startup with the names of any
    /// that are missing, instead of failing later on the first database call or token. Values are never logged.
    /// </summary>
    public static class RequiredSecrets
    {
        public const string PlatformDb = "AppSettings:DowhattaDB:PlatformDBConnectionString";
        public const string ProductDb = "AppSettings:DowhattaDB:ProductDBConnectionString";
        public const string JwtSecret = "AppSettings:JwtSettings:SecretKey";
        public const string LicenseSigningKey = "LicenseManagement:SigningKey";

        /// <summary>HMAC-SHA256 keys shorter than 32 bytes are rejected by the token handler anyway.</summary>
        private const int MinimumKeyLength = 32;

        public static void EnsurePresent(IConfiguration configuration, params string[] keys)
        {
            var problems = new List<string>();
            foreach (var key in keys)
            {
                var value = configuration[key];
                if (string.IsNullOrWhiteSpace(value))
                    problems.Add($"{key} is not set (Key Vault secret '{KeyVaultName(key)}', environment variable '{EnvironmentName(key)}').");
                else if ((key == JwtSecret || key == LicenseSigningKey) && value.Length < MinimumKeyLength)
                    problems.Add($"{key} is shorter than {MinimumKeyLength} characters.");
            }

            if (problems.Count > 0)
                throw new InvalidOperationException(
                    "Missing or weak secrets. Set them in Azure Key Vault (AzureKeyVaultEndPoints), as environment variables, " +
                    "or locally with 'dotnet user-secrets set'. See docs/secrets.md." + Environment.NewLine +
                    string.Join(Environment.NewLine, problems));
        }

        /// <summary>Key Vault secret names can't contain ':'; KeyVaultSecretManager maps '--' back to ':'.</summary>
        public static string KeyVaultName(string key) => key.Replace(":", "--");

        public static string EnvironmentName(string key) => key.Replace(":", "__");
    }
}
