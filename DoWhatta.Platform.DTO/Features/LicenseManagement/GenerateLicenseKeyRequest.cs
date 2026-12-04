using System.ComponentModel.DataAnnotations;

namespace DoWhatta.Platform.DTO.Features.LicenseManagement.Models
{
    /// <summary>
    /// Request model for generating a license key
    /// </summary>
    public class GenerateLicenseKeyRequest
    {
        /// <summary>
        /// Organization ID for the license
        /// </summary>
        [Required]
        public int OrganizationId { get; set; }

        /// <summary>
        /// Product ID for the license
        /// </summary>
        [Required]
        public int ProductId { get; set; }

        /// <summary>
        /// Optional custom license key value. If not provided, a unique key will be generated.
        /// </summary>
        public string? CustomLicenseKey { get; set; }

        /// <summary>
        /// Optional expiration date for the license
        /// </summary>
        public DateTime? ExpirationDate { get; set; }
    }
}
