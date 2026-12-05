using System.ComponentModel.DataAnnotations;

namespace DoWhatta.Platform.Entities
{
    /// <summary>Konnet brand partner.</summary>
    public class Brand : BaseEntity, IOrganizationScoped
    {
        public int OrganizationId { get; set; }
        [Required]
        [MaxLength(256)]
        public string BrandName { get; set; } = default!;
        [Required]
        [MaxLength(100)]
        public string Industry { get; set; } = default!;
        [MaxLength(256)]
        public string? Website { get; set; }
        [Required]
        [MaxLength(256)]
        public string ContactName { get; set; } = default!;
        [Required]
        [MaxLength(256)]
        public string Email { get; set; } = default!;
        [Required]
        [MaxLength(20)]
        public string Phone { get; set; } = default!;
        [MaxLength(50)]
        public string? Status { get; set; }
    }
}
