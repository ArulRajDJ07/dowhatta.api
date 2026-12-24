using System.Globalization;
using DoWhatta.API.Product.Apps.Konnet.Features.Home;
using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;
using DoWhatta.Platform.Core.DependencyInjection;
using DoWhatta.Platform.DTO.Features.PromotionPosts.Models;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Product.Apps.Konnet.Features.PromotionPosts
{
    /// <summary>The result of a rule-checked action: a value, or the HTTP status and message to answer with.</summary>
    public sealed record Outcome<T>(T? Value, int Status, string? Error, string? Field = null)
    {
        public bool Ok => Error is null;
        public static Outcome<T> Success(T value) => new(value, 200, null);
        public static Outcome<T> Fail(int status, string error, string? field = null) => new(default, status, error, field);
    }

    public interface IPromotionRepliesService : IscopedService
    {
        /// <summary>The promotion posts the caller may see, each with the caller's current decision.</summary>
        Task<List<PromotionRequestItem>> ListFor(KonnetCaller caller, CancellationToken ct = default);

        /// <summary>One post with its conversation, or 404 when the caller may not see it.</summary>
        Task<Outcome<CampaignDetails>> Details(KonnetCaller caller, int postId, CancellationToken ct = default);

        /// <summary>Records an Accept, Negotiate or Reject (apartment partner) or a Comment (the post's brand).</summary>
        Task<Outcome<CampaignDetails>> Reply(KonnetCaller caller, int postId, PromotionReplyRequest request, CancellationToken ct = default);
    }

    /// <summary>
    /// Who may reply to which promotion post (the Campaign Details page of the Konnet deck, slide 8):
    /// <list type="bullet">
    /// <item>An apartment partner answers a post for one of their own apartments (ApartmentContactNumber = caller's number):
    /// Accept, Negotiate (a message is required) or Reject. The apartment's latest answer is its current one, and it can
    /// change it while the post is Open.</item>
    /// <item>The brand that owns the post (Brand.Phone = caller's number) can only comment, on an apartment that has already
    /// answered. It cannot answer for an apartment.</item>
    /// <item>Admin can see everything and answers nothing. A field partner has no access.</item>
    /// <item>Nobody can reply once the post is not Open.</item>
    /// <item>A caller sees only their own conversations: an apartment its own, a brand all on its own posts, Admin all.</item>
    /// </list>
    /// </summary>
    public sealed class PromotionRepliesService(IPromotionPostRepository posts, IPromotionReplyRepository replies,
        IApartmentsRepository apartments, IBrandRepository brands) : IPromotionRepliesService
    {
        public const string Open = "Open";
        public const int MaxMessage = 1000;

        public async Task<List<PromotionRequestItem>> ListFor(KonnetCaller caller, CancellationToken ct = default)
        {
            var ctx = await Load(ct);
            var visible = ctx.Posts.Where(p => CanSee(caller, ctx, p)).OrderByDescending(p => p.Id).ToList();
            return visible.Select(p =>
            {
                var mine = MyReplies(caller, ctx, p.Id);
                return new PromotionRequestItem(p.Id, p.Title, p.BrandId, ctx.Brands.GetValueOrDefault(p.BrandId)?.BrandName, p.TargetLocation,
                    p.StartDate, p.EndDate, Budget(p), p.VenueTypes, p.Status, CurrentDecision(mine),
                    ctx.Replies.Count(r => r.PromotionPostId == p.Id && r.Decision != PromotionDecisions.Comment));
            }).ToList();
        }

        public async Task<Outcome<CampaignDetails>> Details(KonnetCaller caller, int postId, CancellationToken ct = default)
        {
            var ctx = await Load(ct);
            var post = ctx.Posts.FirstOrDefault(p => p.Id == postId);
            return post is null || !CanSee(caller, ctx, post)
                ? Outcome<CampaignDetails>.Fail(404, "Not found")
                : Outcome<CampaignDetails>.Success(Build(caller, ctx, post));
        }

        public async Task<Outcome<CampaignDetails>> Reply(KonnetCaller caller, int postId, PromotionReplyRequest request, CancellationToken ct = default)
        {
            var ctx = await Load(ct);
            var post = ctx.Posts.FirstOrDefault(p => p.Id == postId);
            if (post is null || !CanSee(caller, ctx, post)) return Outcome<CampaignDetails>.Fail(404, "Not found");
            if (caller.Mobile is null) return Outcome<CampaignDetails>.Fail(403, "Sign in with your mobile number (OTP) first.");
            if (!string.Equals(post.Status, Open, StringComparison.OrdinalIgnoreCase))
                return Outcome<CampaignDetails>.Fail(409, "This promotion is closed, so it no longer takes replies.");

            var message = request.Message?.Trim();
            if (message is { Length: > MaxMessage }) return Outcome<CampaignDetails>.Fail(400, $"Keep the message to {MaxMessage} characters.", nameof(request.Message));

            // The brand's comment box sends no decision: from the brand that owns the post, no decision means a comment.
            var decision = string.IsNullOrWhiteSpace(request.Decision) && OwnsPost(caller, ctx, post) ? PromotionDecisions.Comment : Normalize(request.Decision);
            if (decision is null)
                return Outcome<CampaignDetails>.Fail(400, "Reply with Accept, Negotiate or Reject.", nameof(request.Decision));

            PromotionReply row;
            if (decision == PromotionDecisions.Comment)
            {
                // Only the brand that owns the post comments, and only on an apartment that has answered.
                if (!OwnsPost(caller, ctx, post))
                    return Outcome<CampaignDetails>.Fail(403, "Only the brand that posted this promotion can comment on it.");
                var apartmentId = request.ApartmentId;
                if (apartmentId is null || !ctx.Replies.Any(r => r.PromotionPostId == post.Id && r.ApartmentId == apartmentId && r.AuthorRole == PromotionReplyAuthors.Apartment))
                    return Outcome<CampaignDetails>.Fail(400, "Choose an apartment that has replied to this promotion.", nameof(request.ApartmentId));
                if (string.IsNullOrEmpty(message)) return Outcome<CampaignDetails>.Fail(400, "Write a comment.", nameof(request.Message));
                row = new PromotionReply { PromotionPostId = post.Id, ApartmentId = apartmentId.Value, AuthorRole = PromotionReplyAuthors.Brand, Decision = decision, Message = message };
            }
            else
            {
                var mine = ctx.Apartments.Where(a => caller.IsMine(a.ContactNumber)).ToList();
                if (!caller.Is(KonnetCaller.ApartmentPartner) || mine.Count == 0)
                    return Outcome<CampaignDetails>.Fail(403, "Only an apartment partner can accept, negotiate or reject a promotion, for their own apartment.");
                Apartments? apartment = request.ApartmentId is { } id ? mine.FirstOrDefault(a => a.Id == id) : (mine.Count == 1 ? mine[0] : null);
                if (apartment is null)
                    return Outcome<CampaignDetails>.Fail(request.ApartmentId is null ? 400 : 403,
                        request.ApartmentId is null ? "Choose which of your apartments is replying." : "You can only reply for your own apartments.", nameof(request.ApartmentId));
                if (decision == PromotionDecisions.Negotiating && string.IsNullOrEmpty(message))
                    return Outcome<CampaignDetails>.Fail(400, "Say what you would like to change.", nameof(request.Message));
                row = new PromotionReply { PromotionPostId = post.Id, ApartmentId = apartment.Id, AuthorRole = PromotionReplyAuthors.Apartment, Decision = decision, Message = message };
            }

            await replies.AddAsync(row, ct);
            ctx.Replies.Add(row);
            return Outcome<CampaignDetails>.Success(Build(caller, ctx, post));
        }

        // ---- rules -------------------------------------------------------------------------------------------

        private static bool OwnsPost(KonnetCaller caller, Ctx ctx, PromotionPost post) =>
            ctx.Brands.TryGetValue(post.BrandId, out var brand) && caller.IsMine(brand.Phone);

        private static bool CanSee(KonnetCaller caller, Ctx ctx, PromotionPost post)
        {
            if (caller.IsAdmin) return true;
            if (caller.Is(KonnetCaller.BrandPartner) && OwnsPost(caller, ctx, post)) return true;
            if (caller.Is(KonnetCaller.ApartmentPartner) && ctx.Apartments.Any(a => caller.IsMine(a.ContactNumber)))
                return string.Equals(post.Status, Open, StringComparison.OrdinalIgnoreCase) || MyReplies(caller, ctx, post.Id).Count > 0;
            return false;
        }

        private static List<PromotionReply> MyReplies(KonnetCaller caller, Ctx ctx, int postId)
        {
            var mine = ctx.Apartments.Where(a => caller.IsMine(a.ContactNumber)).Select(a => a.Id).ToHashSet();
            return ctx.Replies.Where(r => r.PromotionPostId == postId && mine.Contains(r.ApartmentId)).ToList();
        }

        /// <summary>The latest Accept / Negotiate / Reject among the replies, ignoring brand comments.</summary>
        private static string? CurrentDecision(IEnumerable<PromotionReply> rows) =>
            rows.Where(r => r.AuthorRole == PromotionReplyAuthors.Apartment).OrderByDescending(r => r.Id).FirstOrDefault()?.Decision;

        private static string? Normalize(string? decision) => decision?.Trim().ToLowerInvariant() switch
        {
            "accept" or "accepted" => PromotionDecisions.Accepted,
            "negotiate" or "negotiating" => PromotionDecisions.Negotiating,
            "reject" or "rejected" => PromotionDecisions.Rejected,
            "comment" => PromotionDecisions.Comment,
            _ => null
        };

        private static CampaignDetails Build(KonnetCaller caller, Ctx ctx, PromotionPost p)
        {
            var brand = ctx.Brands.GetValueOrDefault(p.BrandId);
            var isOpen = string.Equals(p.Status, Open, StringComparison.OrdinalIgnoreCase);
            var all = ctx.Replies.Where(r => r.PromotionPostId == p.Id);
            var shown = caller.IsAdmin || OwnsPost(caller, ctx, p) ? all : MyReplies(caller, ctx, p.Id).AsEnumerable();
            var mine = caller.Is(KonnetCaller.ApartmentPartner) ? MyReplies(caller, ctx, p.Id) : new List<PromotionReply>();
            var items = shown.OrderBy(r => r.Id)
                .Select(r => new PromotionReplyItem(r.Id, r.ApartmentId, ctx.Apartments.FirstOrDefault(a => a.Id == r.ApartmentId)?.ApartmentName,
                    r.AuthorRole, r.Decision, r.Message, r.CreatedAt)).ToList();
            var canComment = isOpen && OwnsPost(caller, ctx, p) && all.Any(r => r.AuthorRole == PromotionReplyAuthors.Apartment);
            var canReply = isOpen && caller.Is(KonnetCaller.ApartmentPartner) && ctx.Apartments.Any(a => caller.IsMine(a.ContactNumber));
            return new CampaignDetails(p.Id, p.Title, p.Description, p.BrandId, brand?.BrandName, brand?.Industry, p.TargetLocation, p.VenueTypes,
                Budget(p), p.OfferToApartment, p.StartDate, p.EndDate, p.Status, CurrentDecision(mine),
                Access: canReply ? "Can reply" : canComment ? "Can comment" : "View only",
                CanReply: canReply,
                CanComment: canComment,
                items);
        }

        private static string? Budget(PromotionPost p)
        {
            static string Rupees(decimal v) => "₹" + v.ToString("N0", CultureInfo.InvariantCulture);
            return (p.BudgetMin, p.BudgetMax) switch
            {
                ({ } lo, { } hi) => $"{Rupees(lo)} - {Rupees(hi)}",
                ({ } lo, null) => $"From {Rupees(lo)}",
                (null, { } hi) => $"Up to {Rupees(hi)}",
                _ => null
            };
        }

        private sealed record Ctx(List<PromotionPost> Posts, List<PromotionReply> Replies, List<Apartments> Apartments, Dictionary<int, Brand> Brands);

        private async Task<Ctx> Load(CancellationToken ct) => new(
            (await posts.FindAllAsync(ct)).ToList(),
            (await replies.FindAllAsync(ct)).ToList(),
            (await apartments.FindAllAsync(a => !a.IsDeleted, ct)).ToList(),
            (await brands.FindAllAsync(ct)).ToDictionary(b => b.Id));
    }
}
