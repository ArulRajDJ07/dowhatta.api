using System.Globalization;
using System.Text.Json;
using DoWhatta.API.Product.Apps.Konnet.Features.Home;
using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Product.Apps.Konnet.Features.Apartmentss
{
    /// <summary>One field that changed: its name and the old and new value as text (null when empty).</summary>
    public sealed record FieldChange(string Field, string? OldValue, string? NewValue);

    /// <summary>One change as Admin sees it.</summary>
    public sealed record ApartmentChangeItem(int Id, int ApartmentId, string ApartmentName, string Kind, string? ChangedByName, string? ChangedByMobile,
        string ChangedByRole, DateTimeOffset ChangedAt, List<FieldChange> Fields, bool NeedsAttention, DateTimeOffset? ReviewedAt, string Summary);

    /// <summary>Keeps the apartment change trail Admin reviews: who added, edited or deleted an apartment, when, and the old and new values.</summary>
    public interface IApartmentChangeLog
    {
        /// <summary>The apartment's values as text, taken before it is saved, to compare against afterwards.</summary>
        Dictionary<string, string?> Snapshot(Apartments apartment);

        /// <summary>Records an add. Does nothing when nobody is identified.</summary>
        Task RecordAdded(KonnetCaller caller, string? callerName, Apartments after, CancellationToken ct);

        /// <summary>Records an edit when something changed; a save with no difference leaves no entry.</summary>
        Task RecordUpdated(KonnetCaller caller, string? callerName, Dictionary<string, string?> before, Apartments after, CancellationToken ct);

        Task RecordDeleted(KonnetCaller caller, string? callerName, Dictionary<string, string?> before, Apartments apartment, CancellationToken ct);

        /// <summary>Changes newest first. <paramref name="needsAttention"/> true: not reviewed yet; false: reviewed; null: all.</summary>
        Task<List<ApartmentChangeItem>> List(bool? needsAttention, int? apartmentId, int take, CancellationToken ct);

        /// <summary>How many changes by others have not been reviewed. For the Admin dashboard.</summary>
        Task<int> CountNeedingAttention(CancellationToken ct);

        /// <summary>Marks one change reviewed. False when there is no such change.</summary>
        Task<bool> MarkReviewed(int id, KonnetCaller admin, CancellationToken ct);

        /// <summary>Marks every change not yet reviewed as reviewed (optionally only one apartment's). Returns how many.</summary>
        Task<int> MarkAllReviewed(int? apartmentId, KonnetCaller admin, CancellationToken ct);
    }

    public sealed class ApartmentChangeLog(IApartmentChangeRepository changes) : IApartmentChangeLog
    {
        // What a partner can change on an apartment. Ownership (FieldPartnerID) and bookkeeping columns are not listed.
        private static readonly (string Name, Func<Apartments, object?> Get)[] Tracked =
        [
            (nameof(Apartments.ApartmentName), a => a.ApartmentName),
            (nameof(Apartments.Address), a => a.Address),
            (nameof(Apartments.City), a => a.City),
            (nameof(Apartments.State), a => a.State),
            (nameof(Apartments.Pincode), a => a.Pincode),
            (nameof(Apartments.ContactPerson), a => a.ContactPerson),
            (nameof(Apartments.ContactNumber), a => a.ContactNumber),
            (nameof(Apartments.Email), a => a.Email),
            (nameof(Apartments.SupportedEventTypes), a => a.SupportedEventTypes),
            (nameof(Apartments.AllowedPromotions), a => a.AllowedPromotions),
            (nameof(Apartments.AvailableAmenities), a => a.AvailableAmenities),
            (nameof(Apartments.IsBookingAdvanceRequired), a => a.IsBookingAdvanceRequired),
            (nameof(Apartments.BookingCharges), a => a.BookingCharges),
            (nameof(Apartments.BookingWindowDays), a => a.BookingWindowDays),
            (nameof(Apartments.NoiseRestrictionTime), a => a.NoiseRestrictionTime),
            (nameof(Apartments.MaxVisitorsAllowed), a => a.MaxVisitorsAllowed),
            (nameof(Apartments.SecurityProtocols), a => a.SecurityProtocols),
            (nameof(Apartments.Latitude), a => a.Latitude),
            (nameof(Apartments.Longitude), a => a.Longitude),
            (nameof(Apartments.TotalHouseholds), a => a.TotalHouseholds),
            (nameof(Apartments.Photos), a => a.Photos),
        ];

        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

        private static string? Text(object? v) => v switch
        {
            null => null,
            string s => string.IsNullOrWhiteSpace(s) ? null : s,
            bool b => b ? "true" : "false",
            IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
            _ => v.ToString()
        };

        public Dictionary<string, string?> Snapshot(Apartments apartment) =>
            Tracked.ToDictionary(t => t.Name, t => Text(t.Get(apartment)));

        /// <summary>The fields whose value differs between the two snapshots, in field order.</summary>
        public static List<FieldChange> Diff(Dictionary<string, string?> before, Dictionary<string, string?> after) =>
            Tracked.Select(t => new FieldChange(t.Name, before.GetValueOrDefault(t.Name), after.GetValueOrDefault(t.Name)))
                .Where(c => !string.Equals(c.OldValue, c.NewValue, StringComparison.Ordinal))
                .ToList();

        public Task RecordAdded(KonnetCaller caller, string? callerName, Apartments after, CancellationToken ct)
        {
            var fields = Snapshot(after).Where(kv => kv.Value is not null).Select(kv => new FieldChange(kv.Key, null, kv.Value)).ToList();
            return Save(caller, callerName, ApartmentChange.Added, after, fields, ct);
        }

        public async Task RecordUpdated(KonnetCaller caller, string? callerName, Dictionary<string, string?> before, Apartments after, CancellationToken ct)
        {
            var fields = Diff(before, Snapshot(after));
            if (fields.Count > 0) await Save(caller, callerName, ApartmentChange.Updated, after, fields, ct);
        }

        public Task RecordDeleted(KonnetCaller caller, string? callerName, Dictionary<string, string?> before, Apartments apartment, CancellationToken ct) =>
            Save(caller, callerName, ApartmentChange.Deleted, apartment,
                before.Where(kv => kv.Value is not null).Select(kv => new FieldChange(kv.Key, kv.Value, null)).ToList(), ct);

        private Task Save(KonnetCaller caller, string? callerName, string kind, Apartments apartment, List<FieldChange> fields, CancellationToken ct)
        {
            var now = DateTimeOffset.UtcNow;
            var role = caller.IsAdmin ? KonnetCaller.Admin
                : caller.Is(KonnetCaller.FieldPartner) ? KonnetCaller.FieldPartner
                : caller.Is(KonnetCaller.ApartmentPartner) ? KonnetCaller.ApartmentPartner : "Other";
            return changes.AddAsync(new ApartmentChange
            {
                ApartmentId = apartment.Id,
                ApartmentName = apartment.ApartmentName ?? "",
                Kind = kind,
                ChangedByMobile = caller.Mobile,
                ChangedByName = callerName,
                ChangedByRole = role,
                ChangedAt = now,
                FieldsJson = JsonSerializer.Serialize(fields, Json),
                // Admin does not need to be told about their own change.
                ReviewedAt = caller.IsAdmin ? now : null,
                ReviewedByMobile = caller.IsAdmin ? caller.Mobile : null
            }, ct);
        }

        public async Task<List<ApartmentChangeItem>> List(bool? needsAttention, int? apartmentId, int take, CancellationToken ct)
        {
            var rows = await changes.FindAllAsync(c =>
                (needsAttention == null || (c.ReviewedAt == null) == needsAttention) && (apartmentId == null || c.ApartmentId == apartmentId), ct);
            return rows.OrderByDescending(c => c.ChangedAt).Take(Math.Clamp(take, 1, 200)).Select(Item).ToList();
        }

        public async Task<int> CountNeedingAttention(CancellationToken ct) =>
            (await changes.FindAllAsync(c => c.ReviewedAt == null, ct)).Count();

        public async Task<bool> MarkReviewed(int id, KonnetCaller admin, CancellationToken ct)
        {
            var row = (await changes.FindAllAsync(c => c.Id == id, ct)).FirstOrDefault();
            if (row is null) return false;
            if (row.ReviewedAt is null) await Review(row, admin, ct);
            return true;
        }

        public async Task<int> MarkAllReviewed(int? apartmentId, KonnetCaller admin, CancellationToken ct)
        {
            var rows = (await changes.FindAllAsync(c => c.ReviewedAt == null && (apartmentId == null || c.ApartmentId == apartmentId), ct)).ToList();
            foreach (var row in rows) await Review(row, admin, ct);
            return rows.Count;
        }

        private Task Review(ApartmentChange row, KonnetCaller admin, CancellationToken ct)
        {
            row.ReviewedAt = DateTimeOffset.UtcNow;
            row.ReviewedByMobile = admin.Mobile;
            return changes.UpdateAsync(row, ct);
        }

        private static ApartmentChangeItem Item(ApartmentChange c)
        {
            var fields = JsonSerializer.Deserialize<List<FieldChange>>(c.FieldsJson, Json) ?? [];
            return new(c.Id, c.ApartmentId, c.ApartmentName, c.Kind, c.ChangedByName, c.ChangedByMobile, c.ChangedByRole, c.ChangedAt,
                fields, c.ReviewedAt is null, c.ReviewedAt, Summary(c.Kind, fields));
        }

        /// <summary>One readable line for lists, e.g. "Booking charges: 500 to 750; City: Pune to Mumbai". The fields array has the full values.</summary>
        public static string Summary(string kind, List<FieldChange> fields)
        {
            if (kind == ApartmentChange.Added) return "New apartment added";
            if (kind == ApartmentChange.Deleted) return "Apartment deleted";
            if (fields.Count == 0) return "No field changes";
            static string Label(string f) => System.Text.RegularExpressions.Regex.Replace(f, "(?<=[a-z])(?=[A-Z])", " ").ToLowerInvariant() is var l ? char.ToUpperInvariant(l[0]) + l[1..] : f;
            static string Value(string? v) => v is null ? "empty" : v.Length > 40 ? v[..40] + "…" : v;
            var text = string.Join("; ", fields.Select(f => $"{Label(f.Field)}: {Value(f.OldValue)} to {Value(f.NewValue)}"));
            return text.Length > 300 ? text[..300] + "…" : text;
        }
    }
}
