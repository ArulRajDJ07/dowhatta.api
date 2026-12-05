using System.ComponentModel.DataAnnotations;

namespace DoWhatta.Platform.Entities
{
    /// <summary>Konnet brand promotion request.</summary>
    public class PromotionPost : BaseEntity, IOrganizationScoped
    {
        public int OrganizationId { get; set; }
        [Required]
        public int BrandId { get; set; }
        [Required]
        [MaxLength(256)]
        public string Title { get; set; } = default!;
        [Required]
        [MaxLength(1000)]
        public string Description { get; set; } = default!;
        [MaxLength(256)]
        public string? TargetLocation { get; set; }
        [MaxLength(200)]
        public string? VenueTypes { get; set; }
        public decimal? BudgetMin { get; set; }
        public decimal? BudgetMax { get; set; }
        [MaxLength(1000)]
        public string? OfferToApartment { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        [Required]
        [MaxLength(50)]
        public string Status { get; set; } = default!;
    }
}
