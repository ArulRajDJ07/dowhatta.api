using System.ComponentModel.DataAnnotations;
using DoWhatta.Platform.DTO.Model;

namespace DoWhatta.Platform.DTO.Features.PromotionPosts.Models
{
    public class AddPromotionPostRequest : BaseModel
    {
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
        [System.Text.Json.Serialization.JsonConverter(typeof(DoWhatta.Platform.DTO.Features.Apartmentss.TextOrListConverter))]
        public string? VenueTypes { get; set; }
        public decimal? BudgetMin { get; set; }
        public decimal? BudgetMax { get; set; }
        [MaxLength(1000)]
        public string? OfferToApartment { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        [Required]
        [MaxLength(50)]
        /// <summary>A new post is Open. The Create Promotion Post form shows Status read-only and does not send it, so it defaults here.</summary>
        public string Status { get; set; } = "Open";
    }
}
