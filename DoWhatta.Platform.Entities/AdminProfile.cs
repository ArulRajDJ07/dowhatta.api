using System.ComponentModel.DataAnnotations;

namespace DoWhatta.Platform.Entities
{
    /// <summary>
    /// What an Admin keeps about themselves: today only their profile picture, shown in the app header. An Admin has no
    /// partner record, so this is found the way partner records are, by mobile number (last 10 digits, see KonnetCaller.PhoneKey).
    /// One row per Admin per organization; the row is created on the first save.
    /// </summary>
    public class AdminProfile : BaseEntity, IOrganizationScoped
    {
        public int OrganizationId { get; set; }

        /// <summary>The Admin's mobile number as a match key: digits only, last 10 kept.</summary>
        [Required]
        [MaxLength(10)]
        public string MobileKey { get; set; } = default!;

        /// <summary>File id (see api/product/files) of the profile picture. Null when none is set.</summary>
        [MaxLength(500)]
        public string? ProfilePhoto { get; set; }
    }
}
