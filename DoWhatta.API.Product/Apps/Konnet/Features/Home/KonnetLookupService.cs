using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;
using DoWhatta.Platform.Core.DependencyInjection;

namespace DoWhatta.API.Product.Apps.Konnet.Features.Home
{
    /// <summary>One choice for a dropdown: the value to save and the text to show.</summary>
    public sealed record LookupItem(object Value, string Text);

    public interface IKonnetLookupService
    {
        /// <summary>The names <see cref="Get"/> knows.</summary>
        IReadOnlyCollection<string> Names { get; }

        /// <summary>Choices for the named lookup, scoped to the caller where the lookup says so. Null for an unknown name.</summary>
        Task<List<LookupItem>?> Get(string name, KonnetCaller caller, CancellationToken ct = default);
    }

    /// <summary>
    /// Choices for Konnet dropdowns that come from data, named in a field's OptionsJson as {"lookup":"apartments"}.
    /// Every list is already limited to the caller's organization by the DbContext. On top of that:
    /// <list type="bullet">
    /// <item><c>apartments</c>: an apartment partner (not admin) gets the apartments whose contact number is theirs;
    /// a brand partner (not admin) gets the apartments listed for booking (latest availability on, not suspended); everyone else gets all.</item>
    /// <item><c>promotion-apartments</c>: for replying to a promotion post. An apartment partner gets their own apartments; a brand
    /// partner gets the apartments that have replied to one of its posts; Admin and everyone else get none.</item>
    /// <item><c>brands</c>: a brand partner (not admin) gets the brands whose phone is theirs; everyone else all.</item>
    /// <item><c>fieldpartners</c> (approved partners only; those without a name appear by mobile number), <c>events</c>, <c>event-categories</c>, <c>amenities</c>: all.</item>
    /// </list>
    /// </summary>
    public sealed class KonnetLookupService(
        IApartmentsRepository apartments,
        IKonnetHomeService home,
        IBrandRepository brands,
        IFieldPartnerRepository fieldPartners,
        IEventRepository events,
        IAmenitiesRepository amenities,
        IPromotionPostRepository promotionPosts,
        IPromotionReplyRepository promotionReplies) : IKonnetLookupService, IscopedService
    {
        public IReadOnlyCollection<string> Names { get; } = new[] { "apartments", "brands", "fieldpartners", "events", "event-categories", "amenities", "promotion-apartments" };

        /// <summary>
        /// A partner who registered through onboarding has no name yet (the draft row has an empty FullName until a later
        /// screen fills it), so the list shows their mobile number instead of dropping them.
        /// </summary>
        private static string PartnerName(DoWhatta.Platform.Entities.FieldPartner p) =>
            !string.IsNullOrWhiteSpace(p.FullName) ? p.FullName : (!string.IsNullOrWhiteSpace(p.MobileNumber) ? p.MobileNumber : $"Partner {p.Id}");

        public async Task<List<LookupItem>?> Get(string name, KonnetCaller caller, CancellationToken ct = default)
        {
            switch (name.Trim().ToLowerInvariant())
            {
                case "apartments":
                {
                    var all = (await apartments.FindAllAsync(a => !a.IsDeleted, ct)).ToList();
                    if (!caller.IsAdmin && caller.Is(KonnetCaller.ApartmentPartner))
                        all = all.Where(a => caller.IsMine(a.ContactNumber)).ToList();
                    else if (!caller.IsAdmin && caller.Is(KonnetCaller.BrandPartner))
                        all = await home.ListedApartments(ct);
                    return all.OrderBy(a => a.ApartmentName)
                        .Select(a => new LookupItem(a.Id, string.IsNullOrWhiteSpace(a.City) ? a.ApartmentName : $"{a.ApartmentName}, {a.City}"))
                        .ToList();
                }
                case "promotion-apartments":
                {
                    var all = (await apartments.FindAllAsync(a => !a.IsDeleted, ct)).ToList();
                    if (!caller.IsAdmin && caller.Is(KonnetCaller.ApartmentPartner))
                        all = all.Where(a => caller.IsMine(a.ContactNumber)).ToList();
                    else if (!caller.IsAdmin && caller.Is(KonnetCaller.BrandPartner))
                    {
                        var myBrands = (await brands.FindAllAsync(ct)).Where(b => caller.IsMine(b.Phone)).Select(b => b.Id).ToHashSet();
                        var myPosts = (await promotionPosts.FindAllAsync(ct)).Where(p => myBrands.Contains(p.BrandId)).Select(p => p.Id).ToHashSet();
                        var replied = (await promotionReplies.FindAllAsync(ct)).Where(r => myPosts.Contains(r.PromotionPostId)
                            && r.AuthorRole == DoWhatta.Platform.Entities.PromotionReplyAuthors.Apartment).Select(r => r.ApartmentId).ToHashSet();
                        all = all.Where(a => replied.Contains(a.Id)).ToList();
                    }
                    else all = new();
                    return all.OrderBy(a => a.ApartmentName)
                        .Select(a => new LookupItem(a.Id, string.IsNullOrWhiteSpace(a.City) ? a.ApartmentName : $"{a.ApartmentName}, {a.City}"))
                        .ToList();
                }
                case "brands":
                {
                    var all = (await brands.FindAllAsync(ct)).ToList();
                    if (!caller.IsAdmin && caller.Is(KonnetCaller.BrandPartner))
                        all = all.Where(b => caller.IsMine(b.Phone)).ToList();
                    return all.OrderBy(b => b.BrandName).Select(b => new LookupItem(b.Id, b.BrandName)).ToList();
                }
                case "fieldpartners":
                    return (await fieldPartners.FindAllAsync(p => !p.IsDeleted && p.ApprovalStatus == "Approved", ct))
                        .Select(p => (p.Id, Name: PartnerName(p), p.City))
                        .OrderBy(p => p.Name)
                        .Select(p => new LookupItem(p.Id, string.IsNullOrWhiteSpace(p.City) ? p.Name : $"{p.Name} ({p.City})"))
                        .ToList();
                case "events":
                    return (await events.FindAllAsync(e => !e.IsDeleted, ct))
                        .OrderBy(e => e.EventName)
                        .Select(e => new LookupItem(e.Id, e.EventName))
                        .ToList();
                case "event-categories":
                    return (await events.FindAllAsync(e => !e.IsDeleted, ct))
                        .Select(e => e.Category?.Trim())
                        .Where(c => !string.IsNullOrWhiteSpace(c))
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .OrderBy(c => c)
                        .Select(c => new LookupItem(c!, c!))
                        .ToList();
                case "amenities":
                    return (await amenities.FindAllAsync(a => !a.IsDeleted, ct))
                        .OrderBy(a => a.AmenityName)
                        .Select(a => new LookupItem(a.AmenityName, a.AmenityName))
                        .ToList();
                default:
                    return null;
            }
        }
    }
}
