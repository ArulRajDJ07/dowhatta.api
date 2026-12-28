using System.ComponentModel.DataAnnotations;

namespace DoWhatta.Platform.Entities
{
    /// <summary>
    /// One add, edit or delete of an apartment, kept so Admin can see what a partner changed: who, when, and the old and new
    /// values. Admin works through the ones that are not reviewed yet (ReviewedAt is null).
    /// </summary>
    public class ApartmentChange : BaseEntity, IOrganizationScoped
    {
        public const string Added = "Added";
        public const string Updated = "Updated";
        public const string Deleted = "Deleted";

        public int OrganizationId { get; set; }
        public int ApartmentId { get; set; }

        /// <summary>The apartment's name when the change was made, so the entry still reads after a rename or delete.</summary>
        [MaxLength(200)]
        public string ApartmentName { get; set; } = default!;

        /// <summary>Added, Updated or Deleted.</summary>
        [MaxLength(20)]
        public string Kind { get; set; } = Updated;

        /// <summary>Mobile number key (last 10 digits) of who made the change. Null when the token has none.</summary>
        [MaxLength(10)]
        public string? ChangedByMobile { get; set; }
        [MaxLength(200)]
        public string? ChangedByName { get; set; }
        /// <summary>The caller's role at the time: Admin, FieldPartner, ApartmentPartner, or Other.</summary>
        [MaxLength(30)]
        public string ChangedByRole { get; set; } = "Other";
        public DateTimeOffset ChangedAt { get; set; }

        /// <summary>JSON array of { field, oldValue, newValue }. For Added, old values are null; for Deleted, new values are null.</summary>
        public string FieldsJson { get; set; } = "[]";

        /// <summary>Set when Admin marks the change as reviewed. Null: still needs attention. Admin's own changes are saved as reviewed.</summary>
        public DateTimeOffset? ReviewedAt { get; set; }
        [MaxLength(10)]
        public string? ReviewedByMobile { get; set; }
    }
}
