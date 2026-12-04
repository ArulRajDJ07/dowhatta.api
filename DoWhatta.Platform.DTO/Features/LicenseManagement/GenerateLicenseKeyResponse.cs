namespace DoWhatta.Platform.DTO.Features.LicenseManagement.Models
{
    /// <summary>
    /// Response model for license key generation
    /// </summary>
    public class GenerateLicenseKeyResponse
    {
        /// <summary>
        /// Base64 encoded license key - ready to be added to appsettings.json
        /// </summary>
        public string EncodedLicenseKey { get; set; } = string.Empty;

        /// <summary>
        /// Decoded license key details for reference
        /// </summary>
        public DecodedLicenseKeyDetails Details { get; set; } = new();

        /// <summary>
        /// Example appsettings.json configuration
        /// </summary>
        public string AppSettingsExample { get; set; } = string.Empty;

        /// <summary>
        /// Product name (if available)
        /// </summary>
        public string? ProductName { get; set; }

        /// <summary>
        /// Organization name (if available)
        /// </summary>
        public string? OrganizationName { get; set; }
    }

    /// <summary>
    /// Decoded license key details for display purposes
    /// </summary>
    public class DecodedLicenseKeyDetails
    {
        public int OrganizationId { get; set; }
        public int ProductId { get; set; }
        public string LicenseKey { get; set; } = string.Empty;
        public DateTime? ExpirationDate { get; set; }
        public DateTime GeneratedAt { get; set; }
    }
}
