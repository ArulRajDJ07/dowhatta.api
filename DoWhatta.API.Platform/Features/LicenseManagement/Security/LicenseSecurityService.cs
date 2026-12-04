using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;

namespace DoWhatta.API.Features.LicenseManagement.Security
{
    /// <summary>
    /// Provides cryptographic security operations for license key generation and validation
    /// Uses HMAC-SHA256 for signing to ensure integrity and authenticity
    /// </summary>
    public class LicenseSecurityService
    {
        private readonly byte[] _signingKey;
        private const int SignatureLength = 32; // HMAC-SHA256 produces 32 bytes

        public LicenseSecurityService(IConfiguration configuration)
        {
            // Load signing key from configuration
            // In production, this should come from Azure Key Vault or secure configuration
            var configKey = configuration["LicenseManagement:SigningKey"] 
                ?? "DEFAULT-INSECURE-KEY-CHANGE-IN-PRODUCTION-MINIMUM-32-CHARS-REQUIRED";
            
            // Derive a strong key using SHA256 to ensure consistent length
            using var sha256 = SHA256.Create();
            _signingKey = sha256.ComputeHash(Encoding.UTF8.GetBytes(configKey));
        }

        /// <summary>
        /// Creates a signed and encoded license key
        /// Format: {Base64(JSON)}.{Base64(HMAC-Signature)}
        /// </summary>
        public string CreateSignedLicenseKey(int organizationId, int productId, string licenseKey)
        {
            // Create compact payload
            var payload = new
            {
                o = organizationId,
                p = productId,
                k = licenseKey,
                t = DateTimeOffset.UtcNow.ToUnixTimeSeconds() // Timestamp for additional security
            };

            // Serialize to JSON
            var json = JsonSerializer.Serialize(payload);
            var payloadBytes = Encoding.UTF8.GetBytes(json);
            var payloadBase64 = Convert.ToBase64String(payloadBytes);

            // Generate HMAC-SHA256 signature
            var signature = ComputeSignature(payloadBytes);
            var signatureBase64 = Convert.ToBase64String(signature);

            // Combine payload and signature with separator
            return $"{payloadBase64}.{signatureBase64}";
        }

        /// <summary>
        /// Validates and decodes a signed license key
        /// Returns null if signature is invalid or data is tampered
        /// </summary>
        public DecodedLicenseData? ValidateAndDecodeKey(string encodedKey)
        {
            try
            {
                // Split into payload and signature
                var parts = encodedKey.Split('.');
                
                // Check for legacy format (no signature) - backward compatibility
                if (parts.Length == 1)
                {
                    return DecodeLegacyFormat(encodedKey);
                }

                if (parts.Length != 2)
                {
                    return null;
                }

                var payloadBase64 = parts[0];
                var signatureBase64 = parts[1];

                // Decode payload
                var payloadBytes = Convert.FromBase64String(payloadBase64);
                var providedSignature = Convert.FromBase64String(signatureBase64);

                // Verify signature
                var expectedSignature = ComputeSignature(payloadBytes);
                if (!CryptographicOperations.FixedTimeEquals(expectedSignature, providedSignature))
                {
                    // Signature verification failed - data has been tampered with
                    return null;
                }

                // Deserialize payload
                var json = Encoding.UTF8.GetString(payloadBytes);
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;

                var result = new DecodedLicenseData
                {
                    OrganizationId = root.GetProperty("o").GetInt32(),
                    ProductId = root.GetProperty("p").GetInt32(),
                    LicenseKey = root.GetProperty("k").GetString() ?? string.Empty,
                    Timestamp = root.TryGetProperty("t", out var timestamp) 
                        ? timestamp.GetInt64() 
                        : 0
                };

                return result;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Supports legacy format for backward compatibility
        /// </summary>
        private DecodedLicenseData? DecodeLegacyFormat(string encodedKey)
        {
            try
            {
                var decodedBytes = Convert.FromBase64String(encodedKey);
                var decodedJson = Encoding.UTF8.GetString(decodedBytes);

                using var doc = JsonDocument.Parse(decodedJson);
                var root = doc.RootElement;

                var result = new DecodedLicenseData();

                // Check for compact format (o, p, k)
                if (root.TryGetProperty("o", out var orgId))
                {
                    result.OrganizationId = orgId.GetInt32();
                    result.ProductId = root.GetProperty("p").GetInt32();
                    result.LicenseKey = root.GetProperty("k").GetString() ?? string.Empty;
                    result.Timestamp = root.TryGetProperty("t", out var t) ? t.GetInt64() : 0;
                }
                // Fallback to legacy format with full property names
                else if (root.TryGetProperty("organizationId", out var legacyOrgId))
                {
                    result.OrganizationId = legacyOrgId.GetInt32();
                    result.ProductId = root.GetProperty("productId").GetInt32();
                    result.LicenseKey = root.GetProperty("licenseKey").GetString() ?? string.Empty;
                }
                else
                {
                    return null;
                }

                return result;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Computes HMAC-SHA256 signature for the given data
        /// </summary>
        private byte[] ComputeSignature(byte[] data)
        {
            using var hmac = new HMACSHA256(_signingKey);
            return hmac.ComputeHash(data);
        }

        /// <summary>
        /// Generates a cryptographically secure random license key
        /// Format: XXXX-XXXX-XXXX-XXXX (16 characters, alphanumeric uppercase)
        /// </summary>
        public static string GenerateSecureLicenseKey()
        {
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
            const int segmentLength = 4;
            const int segmentCount = 4;

            var segments = new string[segmentCount];

            for (int i = 0; i < segmentCount; i++)
            {
                var segment = new char[segmentLength];
                for (int j = 0; j < segmentLength; j++)
                {
                    segment[j] = chars[RandomNumberGenerator.GetInt32(chars.Length)];
                }
                segments[i] = new string(segment);
            }

            return string.Join("-", segments);
        }
    }

    /// <summary>
    /// Represents decoded license data after validation
    /// </summary>
    public class DecodedLicenseData
    {
        public int OrganizationId { get; set; }
        public int ProductId { get; set; }
        public string LicenseKey { get; set; } = string.Empty;
        public long Timestamp { get; set; }
    }
}
