using System.Globalization;
using DoWhatta.API.Product.Apps.Konnet.Features.Bookings;
using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;
using DoWhatta.Platform.Core.DependencyInjection;

namespace DoWhatta.API.Product.Apps.Konnet.Features.Home
{
    /// <summary>One day of the booking calendar, ready to draw. Status is "booked" (a Confirmed booking), "pending" (only requests waiting) or "free".</summary>
    public sealed record CalendarDay(string Date, string Day, string Status, int Count, string Label);

    public interface IKonnetCalendarService : IscopedService
    {
        /// <summary>The next <paramref name="days"/> days (1 to 31) from <paramref name="date"/> for the caller's apartments, empty days included. Null when the caller has no mobile number.</summary>
        Task<List<CalendarDay>?> ApartmentPartner(KonnetCaller caller, DateTime date, int days, CancellationToken ct = default);
    }

    /// <summary>
    /// The apartment partner's booking calendar. The rule lives here, once: cancelled bookings are left out, a day with any Confirmed booking is "booked",
    /// a day with only Pending ones is "pending", the rest are "free". The screen only says how many days to ask for.
    /// </summary>
    public sealed class KonnetCalendarService(IApartmentsRepository apartments, IBookingRepository bookings) : IKonnetCalendarService
    {
        public const int DefaultDays = 14, MaxDays = 31;

        public async Task<List<CalendarDay>?> ApartmentPartner(KonnetCaller caller, DateTime date, int days, CancellationToken ct = default)
        {
            if (caller.Mobile is null) return null;
            days = days <= 0 ? DefaultDays : Math.Min(days, MaxDays);
            var start = date.Date;
            var ids = (await apartments.FindAllAsync(a => !a.IsDeleted, ct)).Where(a => caller.IsMine(a.ContactNumber)).Select(a => a.Id).ToHashSet();
            var live = ids.Count == 0 ? [] : (await bookings.FindAllAsync(b => ids.Contains(b.ApartmentId) && b.BookingDate >= start && b.BookingDate < start.AddDays(days), ct))
                .Where(b => !BookingResponseRules.IsCancelled(b.Status)).ToList();
            return Enumerable.Range(0, days).Select(i =>
            {
                var d = start.AddDays(i);
                var on = live.Where(b => b.BookingDate.Date == d).ToList();
                var booked = on.Count(b => BookingResponseRules.IsConfirmed(b.Status));
                var status = booked > 0 ? "booked" : on.Count > 0 ? "pending" : "free";
                var label = status == "free" ? "No bookings" : status == "booked" ? $"{booked} booked" + (on.Count > booked ? $", {on.Count - booked} pending" : "") : $"{on.Count} pending";
                return new CalendarDay(d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), d.ToString("ddd d MMM", CultureInfo.InvariantCulture), status, on.Count, label);
            }).ToList();
        }
    }
}
