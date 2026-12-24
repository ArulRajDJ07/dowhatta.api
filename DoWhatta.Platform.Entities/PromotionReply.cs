using System.ComponentModel.DataAnnotations;

namespace DoWhatta.Platform.Entities
{
    /// <summary>
    /// One entry in the conversation between a brand's promotion post and one apartment: the apartment partner's
    /// Accept / Negotiate / Reject, and the brand's comments back. The apartment's current answer is its latest decision.
    /// </summary>
    public class PromotionReply : BaseEntity, IOrganizationScoped
    {
        public int OrganizationId { get; set; }
        [Required]
        public int PromotionPostId { get; set; }
        [Required]
        public int ApartmentId { get; set; }
        /// <summary>Who wrote it: Apartment or Brand (see <see cref="PromotionReplyAuthors"/>).</summary>
        [Required]
        [MaxLength(50)]
        public string AuthorRole { get; set; } = default!;
        /// <summary>Accepted, Negotiating, Rejected (apartment) or Comment (brand); see <see cref="PromotionDecisions"/>.</summary>
        [Required]
        [MaxLength(50)]
        public string Decision { get; set; } = default!;
        [MaxLength(1000)]
        public string? Message { get; set; }
    }

    public static class PromotionReplyAuthors
    {
        public const string Apartment = "Apartment";
        public const string Brand = "Brand";
    }

    public static class PromotionDecisions
    {
        public const string Accepted = "Accepted";
        public const string Negotiating = "Negotiating";
        public const string Rejected = "Rejected";
        public const string Comment = "Comment";
    }
}
