namespace DoWhatta.Platform.DTO.Features.PromotionPosts.Models
{
    /// <summary>Body of POST promotionpost/{id}/reply. Decision is Accept, Negotiate or Reject (apartment partner) or Comment (brand).</summary>
    public class PromotionReplyRequest
    {
        public string? Decision { get; set; }
        public string? Message { get; set; }
        /// <summary>The apartment the reply is about. Optional for an apartment partner who has one apartment.</summary>
        public int? ApartmentId { get; set; }
    }

    /// <summary>One row of the Promotion Requests list.</summary>
    public sealed record PromotionRequestItem(int Id, string Title, int BrandId, string? BrandName, string? TargetLocation,
        DateTime? StartDate, DateTime? EndDate, string? Budget, string? VenueTypes, string Status, string? MyDecision, int ReplyCount);

    public sealed record PromotionReplyItem(int Id, int ApartmentId, string? ApartmentName, string AuthorRole, string Decision, string? Message, DateTimeOffset? CreatedAt);

    /// <summary>
    /// Campaign Details: the post, its brand, the conversation the caller may see, and what the caller may do.
    /// <c>Access</c> is "Can reply" or "View only" as text, so a page can show or hide its reply form with a render condition.
    /// </summary>
    public sealed record CampaignDetails(int Id, string Title, string Description, int BrandId, string? BrandName, string? BrandIndustry,
        string? TargetLocation, string? VenueTypes, string? Budget, string? OfferToApartment, DateTime? StartDate, DateTime? EndDate,
        string Status, string? MyDecision, string Access, bool CanReply, bool CanComment, List<PromotionReplyItem> Replies);
}
