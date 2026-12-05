using DoWhatta.Platform.DTO.Model;

namespace DoWhatta.Platform.DTO.Features.PromotionPosts.Models
{
    public class PromotionPostResponse : BaseModel
    {
        public int Id { get; set; }
        public int OrganizationId { get; set; }
        public int BrandId { get; set; }
        public string Title { get; set; } = default!;
        public string Description { get; set; } = default!;
        public string? TargetLocation { get; set; }
        public string? VenueTypes { get; set; }
        public decimal? BudgetMin { get; set; }
        public decimal? BudgetMax { get; set; }
        public string? OfferToApartment { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public string Status { get; set; } = default!;
    }
}
