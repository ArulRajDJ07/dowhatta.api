using System.ComponentModel.DataAnnotations;

namespace DoWhatta.Platform.Entities
{
    /// <summary>
    /// What an Admin (and any role without a partner record) keeps about themselves: the profile picture and the name, shown in the app header. An Admin has no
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

        /// <summary>
        /// The name the person saved for the app header. Used by every role that has no partner record of its own
        /// (Admin, Apartment Partner, Brand Partner); the table keeps its name, one row per mobile number. Null: the header shows the role.
        /// </summary>
        [MaxLength(100)]
        public string? DisplayName { get; set; }
    }
}
