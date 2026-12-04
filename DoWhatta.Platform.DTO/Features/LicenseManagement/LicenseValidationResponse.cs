using DoWhatta.Platform.DTO.Features.ProductNavigations.Models;

namespace DoWhatta.Platform.DTO.Features.LicenseManagement.Models
{
    /// <summary>
    /// Response model for license validation
    /// </summary>
    public class LicenseValidationResponse
    {
        /// <summary>
        /// Indicates whether the license validation was successful
        /// </summary>
        public bool IsValid { get; set; }

        /// <summary>
        /// Validation message providing details about the validation result
        /// </summary>
        public string ValidationMessage { get; set; } = string.Empty;

        /// <summary>
        /// Organization ID extracted from the license key
        /// </summary>
        public int? OrganizationId { get; set; }

        /// <summary>
        /// Product ID extracted from the license key
        /// </summary>
        public int? ProductId { get; set; }

        /// <summary>
        /// License key extracted from the encoded key
        /// </summary>
        public string? LicenseKey { get; set; }

        /// <summary>
        /// Product navigation menu for the validated product (populated if validation succeeds)
        /// </summary>
        public NavMenu? ProductNavigation { get; set; }

        /// <summary>
        /// Permission level for the user (placeholder - to be implemented later)
        /// </summary>
        public string? PermissionLevel { get; set; }

        /// <summary>
        /// Additional metadata from ApplicationProductSnapshot (to be implemented later)
        /// </summary>
        public object? ApplicationProductSnapshot { get; set; }
    }

    /// <summary>
    /// Internal model for decoded license key data
    /// </summary>
    public class DecodedLicenseKey
    {
        public int OrganizationId { get; set; }
        public int ProductId { get; set; }
        public string LicenseKey { get; set; } = string.Empty;
    }
}
