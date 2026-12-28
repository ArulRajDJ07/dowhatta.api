using System.Globalization;
using DoWhatta.API.Product.Apps.Konnet.Features.Home;
using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;
using DoWhatta.Platform.Core.DependencyInjection;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Product.Apps.Konnet.Features.Bookings
{
    /// <summary>A booking in the Admin list, with names in place of ids. Partner is the apartment's contact person (apartment partners have no table), FieldPartner the one who added the apartment.</summary>
    public sealed record AdminBookingRow(int Id, DateTime BookingDate, string TimeSlot, string Status, decimal Amount,
        int BrandId, string? BrandName, int ApartmentId, string? ApartmentName, string? City, string? Partner, string? FieldPartner,
        int EventId, string? EventName, bool CanConfirm = false, bool CanDecline = false);

    /// <summary>One day of the heatmap: how many live (not cancelled) bookings fall on it.</summary>
    public sealed record HeatmapDay(string Date, int Day, int Bookings, decimal Amount, string Label);

    /// <summary>One event and how many live bookings it has at the caller's apartments.</summary>
    public sealed record EventPopularity(int EventId, string EventName, int Bookings, int Percent);

    /// <summary>One booking with names, and the forecast for its apartment. Forecast is an estimate (see <see cref="BookingForecast"/>).</summary>
    public sealed record BookingDetail(int Id, DateTime BookingDate, string TimeSlot, string Status, decimal Amount, string? CampaignNotes,
        int ApartmentId, string? ApartmentName, string? Address, string? City, string? ContactPerson, string? ContactNumber,
        int BrandId, string? BrandName, int EventId, string? EventName, string? EventCategory, ForecastResult Forecast, bool CanConfirm = false, bool CanDecline = false);

    public interface IKonnetBookingInsightsService
    {
        /// <summary>Every booking with names, newest first; optionally only one status. For Admin.</summary>
        Task<List<AdminBookingRow>> AdminList(string? status, CancellationToken ct = default);

        /// <summary>
        /// Days with their live booking counts, for <paramref name="months"/> months from the month of <paramref name="today"/>.
        /// Null when the caller may not see these figures (a missing or foreign apartment, or a role that has none).
        /// </summary>
        Task<List<HeatmapDay>?> Heatmap(KonnetCaller caller, DateTime today, int months, int? apartmentId, CancellationToken ct = default);

        /// <summary>Events by live bookings at the caller's apartments, most booked first. Null when the caller may not see them.</summary>
        Task<List<EventPopularity>?> Popularity(KonnetCaller caller, int? apartmentId, CancellationToken ct = default);

        /// <summary>The forecast for the caller's apartments (or one). Null when the caller may not see them.</summary>
        Task<ForecastResult?> Forecast(KonnetCaller caller, DateTime today, int? apartmentId, CancellationToken ct = default);

        /// <summary>A booking with names and its apartment's forecast. Null when there is no such booking or it is not the caller's to see.</summary>
        Task<BookingDetail?> Detail(KonnetCaller caller, DateTime today, int bookingId, CancellationToken ct = default);
    }

    /// <summary>
    /// Booking figures from the bookings that already exist (no tables of its own). Who sees what: Admin sees every apartment;
    /// an apartment partner only the apartments with their number as contact; anyone else nothing. Rows are limited to the
    /// caller's organization by the DbContext.
    /// </summary>
    public sealed class KonnetBookingInsightsService(
        IBookingRepository bookings,
        IApartmentsRepository apartments,
        IBrandRepository brands,
        IEventRepository events,
        IFieldPartnerRepository fieldPartners,
        Microsoft.Extensions.Configuration.IConfiguration? config = null) : IKonnetBookingInsightsService, IscopedService
    {
        private DateTime Today => BookingClock.Today(config?[BookingClock.Setting]);

        public const string Cancelled = "Cancelled";
        public const int MaxMonths = 6;

        private static bool Live(Booking b) => !string.Equals(b.Status?.Trim(), Cancelled, StringComparison.OrdinalIgnoreCase);

        public async Task<List<AdminBookingRow>> AdminList(string? status, CancellationToken ct = default)
        {
            var list = (await bookings.FindAllAsync(ct)).AsEnumerable();
            if (!string.IsNullOrWhiteSpace(status))
                list = list.Where(b => string.Equals(b.Status?.Trim(), status.Trim(), StringComparison.OrdinalIgnoreCase));
            var rows = list.ToList();

            var allApartments = (await apartments.FindAllAsync(ct)).ToDictionary(a => a.Id);
            var brandNames = (await brands.FindAllAsync(ct)).ToDictionary(b => b.Id, b => b.BrandName);
            var eventNames = (await events.FindAllAsync(ct)).ToDictionary(e => e.Id, e => e.EventName);
            var partnerNames = (await fieldPartners.FindAllAsync(ct)).ToDictionary(p => p.Id, p => p.FullName);

            return rows.OrderByDescending(b => b.BookingDate).ThenByDescending(b => b.Id).Select(b =>
            {
                allApartments.TryGetValue(b.ApartmentId, out var a);
                var fieldPartner = a is null ? null : partnerNames.GetValueOrDefault(a.FieldPartnerID);
                return new AdminBookingRow(b.Id, b.BookingDate, b.TimeSlot, b.Status, b.Amount,
                    b.BrandId, brandNames.GetValueOrDefault(b.BrandId), b.ApartmentId, a?.ApartmentName, a?.City,
                    a?.ContactPerson, string.IsNullOrWhiteSpace(fieldPartner) ? null : fieldPartner,
                    b.EventId, eventNames.GetValueOrDefault(b.EventId),
                    BookingResponseRules.CanConfirm(b.Status, b.BookingDate, Today), BookingResponseRules.CanDecline(b.Status));
            }).ToList();
        }

        public async Task<List<HeatmapDay>?> Heatmap(KonnetCaller caller, DateTime today, int months, int? apartmentId, CancellationToken ct = default)
        {
            var scope = await Scope(caller, apartmentId, ct);
            if (scope is null) return null;

            months = Math.Clamp(months, 1, MaxMonths);
            var first = new DateTime(today.Year, today.Month, 1);
            var end = first.AddMonths(months);
            var ids = scope.Select(a => a.Id).ToHashSet();
            var counts = ids.Count == 0
                ? new Dictionary<DateTime, (int Count, decimal Amount)>()
                : (await bookings.FindAllAsync(b => ids.Contains(b.ApartmentId) && b.BookingDate >= first && b.BookingDate < end, ct))
                    .Where(Live)
                    .GroupBy(b => b.BookingDate.Date)
                    .ToDictionary(g => g.Key, g => (g.Count(), g.Sum(b => b.Amount)));

            var days = new List<HeatmapDay>();
            for (var d = first; d < end; d = d.AddDays(1))
            {
                var (count, amount) = counts.GetValueOrDefault(d);
                days.Add(new HeatmapDay(d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), d.Day, count, amount,
                    count == 0 ? "No bookings" : count == 1 ? "1 booking" : $"{count} bookings"));
            }
            return days;
        }

        public async Task<List<EventPopularity>?> Popularity(KonnetCaller caller, int? apartmentId, CancellationToken ct = default)
        {
            var scope = await Scope(caller, apartmentId, ct);
            if (scope is null) return null;
            var ids = scope.Select(a => a.Id).ToHashSet();
            if (ids.Count == 0) return new();

            var live = (await bookings.FindAllAsync(b => ids.Contains(b.ApartmentId), ct)).Where(Live).ToList();
            var names = (await events.FindAllAsync(ct)).ToDictionary(e => e.Id, e => e.EventName);
            return live.GroupBy(b => b.EventId)
                .Select(g => new EventPopularity(g.Key, names.GetValueOrDefault(g.Key) ?? $"Event {g.Key}", g.Count(), (int)Math.Round(100.0 * g.Count() / live.Count)))
                .OrderByDescending(p => p.Bookings).ThenBy(p => p.EventName)
                .ToList();
        }

        public async Task<ForecastResult?> Forecast(KonnetCaller caller, DateTime today, int? apartmentId, CancellationToken ct = default)
        {
            var scope = await Scope(caller, apartmentId, ct);
            if (scope is null) return null;
            return await ForecastFor(scope, today, ct);
        }

        public async Task<BookingDetail?> Detail(KonnetCaller caller, DateTime today, int bookingId, CancellationToken ct = default)
        {
            var booking = (await bookings.FindAllAsync(b => b.Id == bookingId, ct)).FirstOrDefault();
            if (booking is null) return null;
            var scope = await Scope(caller, booking.ApartmentId, ct);
            var apartment = scope?.FirstOrDefault();
            if (apartment is null) return null;

            var brand = (await brands.FindAllAsync(b => b.Id == booking.BrandId, ct)).FirstOrDefault();
            var ev = (await events.FindAllAsync(e => e.Id == booking.EventId, ct)).FirstOrDefault();
            return new BookingDetail(booking.Id, booking.BookingDate, booking.TimeSlot, booking.Status, booking.Amount, booking.CampaignNotes,
                apartment.Id, apartment.ApartmentName, apartment.Address, apartment.City, apartment.ContactPerson, apartment.ContactNumber,
                booking.BrandId, brand?.BrandName, booking.EventId, ev?.EventName, ev?.Category, await ForecastFor(scope!, today, ct),
                BookingResponseRules.CanConfirm(booking.Status, booking.BookingDate, Today), BookingResponseRules.CanDecline(booking.Status));
        }

        private async Task<ForecastResult> ForecastFor(List<Apartments> scope, DateTime today, CancellationToken ct)
        {
            var name = scope.Count == 1 ? scope[0].ApartmentName : scope.Count == 0 ? "No apartments" : $"All {scope.Count} apartments";
            var ids = scope.Select(a => a.Id).ToHashSet();
            var day = today.Date;
            var from = day.AddDays(-7 * BookingForecast.WeeksLookedAt);
            var until = day.AddDays(7 * BookingForecast.WeeksAhead);
            var near = ids.Count == 0
                ? new List<Booking>()
                : (await bookings.FindAllAsync(b => ids.Contains(b.ApartmentId) && b.BookingDate >= from && b.BookingDate < until, ct)).Where(Live).ToList();
            var past = near.Where(b => b.BookingDate.Date < day).Select(b => b.BookingDate).ToList();
            var ahead = near.Count(b => b.BookingDate.Date >= day);
            return BookingForecast.Estimate(past, day, ahead, name);
        }

        /// <summary>
        /// The apartments the caller may see figures for: Admin all (or the one asked for); an apartment partner their own (or
        /// the one asked for, if it is theirs). Null for any other role, or for an apartment that is not theirs or does not exist.
        /// </summary>
        private async Task<List<Apartments>?> Scope(KonnetCaller caller, int? apartmentId, CancellationToken ct)
        {
            if (!caller.IsAdmin && !(caller.Is(KonnetCaller.ApartmentPartner) && caller.Mobile is not null)) return null;
            var all = (await apartments.FindAllAsync(a => !a.IsDeleted, ct)).ToList();
            if (!caller.IsAdmin) all = all.Where(a => caller.IsMine(a.ContactNumber)).ToList();
            if (apartmentId is null) return all;
            var one = all.Where(a => a.Id == apartmentId).ToList();
            return one.Count == 0 ? null : one;
        }
    }
}
