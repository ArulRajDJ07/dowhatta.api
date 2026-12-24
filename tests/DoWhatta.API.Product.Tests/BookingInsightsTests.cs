using System.Linq.Expressions;
using System.Security.Claims;
using DoWhatta.API.Product.Apps.Konnet.Features.Bookings;
using DoWhatta.API.Product.Apps.Konnet.Features.Home;
using DoWhatta.API.Product.Controllers.Konnet;
using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;
using DoWhatta.Platform.Data.Base;
using DoWhatta.Platform.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace DoWhatta.API.Product.Tests
{
    /// <summary>The booking views: who sees which figures, what the heatmap counts, and the forecast's "too little data" rule.</summary>
    public class BookingInsightsTests
    {
        private class Rows<T>(List<T> list) : IBaseRepository<T> where T : class
        {
            public Task<T> FindByIdAsync(long id, CancellationToken c = default) => throw new NotSupportedException();
            public Task<IEnumerable<T>> FindAllAsync(Expression<Func<T, bool>> e, CancellationToken c = default) => Task.FromResult(list.Where(e.Compile()));
            public Task<IEnumerable<T>> FindAllAsync(CancellationToken c = default) => Task.FromResult<IEnumerable<T>>(list);
            public Task<T> FindorAddSync(Expression<Func<T, bool>> e, T x, CancellationToken c = default) => throw new NotSupportedException();
            public Task<T> AddAsync(T x, CancellationToken c = default) => throw new NotSupportedException();
            public Task<T> UpdateAsync(T x, CancellationToken c = default) => throw new NotSupportedException();
            public Task DeleteAsync(T x, CancellationToken c = default) => throw new NotSupportedException();
        }
        private sealed class BookingRows(List<Booking> l) : Rows<Booking>(l), IBookingRepository { }
        private sealed class ApartmentRows(List<Apartments> l) : Rows<Apartments>(l), IApartmentsRepository { }
        private sealed class BrandRows(List<Brand> l) : Rows<Brand>(l), IBrandRepository { }
        private sealed class EventRows(List<Event> l) : Rows<Event>(l), IEventRepository { public Task<int> AddRangeAsync(ICollection<Event> e) => throw new NotSupportedException(); }
        private sealed class PartnerRows(List<FieldPartner> l) : Rows<FieldPartner>(l), IFieldPartnerRepository { }

        private static readonly DateTime Today = new(2026, 12, 24);

        // Sunrise (1) and Lakeview (2) are Ravi's (9990000001); Hillcrest (3) is someone else's. Bookings: 6 at Sunrise, 1 at Lakeview, 1 cancelled, 2 at Hillcrest.
        private static IKonnetBookingInsightsService Service(List<Booking>? bookings = null)
        {
            var apartments = new List<Apartments>
            {
                new() { Id = 1, ApartmentName = "Sunrise", City = "Chennai", ContactPerson = "Ravi", ContactNumber = "99900 00001", FieldPartnerID = 7 },
                new() { Id = 2, ApartmentName = "Lakeview", ContactNumber = "+91 9990000001" },
                new() { Id = 3, ApartmentName = "Hillcrest", ContactNumber = "9990000002", ContactPerson = "Meena" },
            };
            bookings ??= new()
            {
                Book(1, 1, 1, Today.AddDays(-50)), Book(2, 1, 1, Today.AddDays(-40)), Book(3, 1, 2, Today.AddDays(-30)),
                Book(4, 1, 2, Today.AddDays(-20)), Book(5, 1, 1, Today.AddDays(-10)), Book(6, 1, 1, Today.AddDays(3)),
                Book(7, 2, 1, Today.AddDays(3)), Book(8, 2, 1, Today.AddDays(5), "Cancelled"),
                Book(9, 3, 1, Today.AddDays(3)), Book(10, 3, 2, Today.AddDays(4)),
            };
            return new KonnetBookingInsightsService(new BookingRows(bookings), new ApartmentRows(apartments),
                new BrandRows([new Brand { Id = 1, BrandName = "FreshMart" }]),
                new EventRows([new Event { Id = 1, EventName = "Sampling", Category = "Promo" }, new Event { Id = 2, EventName = "Launch", Category = "Promo" }]),
                new PartnerRows([new FieldPartner { Id = 7, FullName = "Anita" }]));
        }

        private static Booking Book(int id, int apartment, int ev, DateTime date, string status = "Confirmed") =>
            new() { Id = id, ApartmentId = apartment, EventId = ev, BrandId = 1, BookingDate = date, TimeSlot = "10:00 AM", Amount = 1000, Status = status };

        private static KonnetCaller Caller(string role, string? mobile = null) =>
            KonnetCaller.From(new ClaimsPrincipal(new ClaimsIdentity(
                new[] { new Claim(ClaimTypes.Role, role) }.Concat(mobile is null ? [] : [new Claim(ClaimTypes.MobilePhone, mobile)]), "test")));

        [Fact]
        public async Task Apartment_partner_heatmap_counts_only_their_apartments_and_skips_cancelled()
        {
            var days = await Service().Heatmap(Caller("ApartmentPartner", "9990000001"), Today, 2, null);
            Assert.NotNull(days);
            Assert.Equal(31 + 31, days!.Count);                          // December and January, every day present
            Assert.Equal("2026-12-01", days[0].Date);
            Assert.Equal(2, days.Single(d => d.Date == "2026-12-27").Bookings);   // Sunrise + Lakeview; Hillcrest is not theirs
            Assert.Equal("2 bookings", days.Single(d => d.Date == "2026-12-27").Label);
            Assert.Equal(0, days.Single(d => d.Date == "2026-12-29").Bookings);   // the cancelled one
            Assert.Equal("No bookings", days.Single(d => d.Date == "2026-12-29").Label);
            Assert.Equal(4, days.Sum(d => d.Bookings));        // the November ones are before the calendar starts
        }

        [Fact]
        public async Task Apartment_partner_cannot_ask_for_another_partners_apartment_and_other_roles_see_nothing()
        {
            var s = Service();
            var ravi = Caller("ApartmentPartner", "9990000001");
            Assert.Null(await s.Heatmap(ravi, Today, 2, 3));
            Assert.Null(await s.Forecast(ravi, Today, 3));
            Assert.Null(await s.Popularity(ravi, 3));
            Assert.Null(await s.Detail(ravi, Today, 9));
            Assert.NotNull(await s.Detail(ravi, Today, 6));

            Assert.Null(await s.Heatmap(Caller("BrandPartner", "9990000001"), Today, 2, null));
            Assert.Null(await s.Heatmap(Caller("FieldPartner", "9990000001"), Today, 2, null));
            Assert.Null(await s.Heatmap(Caller("ApartmentPartner"), Today, 2, null));    // no mobile number in the token
            Assert.NotNull(await s.Heatmap(Caller("Admin"), Today, 2, 3));
        }

        [Fact]
        public async Task Admin_sees_all_apartments_in_the_heatmap()
        {
            var days = await Service().Heatmap(Caller("Admin"), Today, 1, null);
            Assert.Equal(6, days!.Sum(d => d.Bookings));          // December only: 2 past, 4 upcoming (the cancelled one is left out)
        }

        [Fact]
        public async Task Popularity_ranks_events_for_the_callers_apartments()
        {
            var list = await Service().Popularity(Caller("ApartmentPartner", "9990000001"), null);
            Assert.Equal(["Sampling", "Launch"], list!.Select(p => p.EventName));
            Assert.Equal([5, 2], list.Select(p => p.Bookings));
            Assert.Equal([71, 29], list.Select(p => p.Percent));
        }

        [Fact]
        public async Task Admin_list_shows_names_not_ids_newest_first_and_can_filter_by_status()
        {
            var all = await Service().AdminList(null);
            Assert.Equal(10, all.Count);
            Assert.Equal(Today.AddDays(5), all[0].BookingDate);
            var one = all.Single(r => r.Id == 6);
            Assert.Equal(("FreshMart", "Sunrise", "Chennai", "Ravi", "Anita", "Sampling"),
                (one.BrandName, one.ApartmentName, one.City, one.Partner, one.FieldPartner, one.EventName));
            Assert.Single(await Service().AdminList("cancelled"));
        }

        [Fact]
        public async Task Controller_admin_list_is_admin_only()
        {
            ActionResult<List<AdminBookingRow>> As(string role) => WithUser(new KonnetBookingInsightsController(Service()), role).Admin(null, default).Result;
            Assert.Equal(403, Assert.IsType<ObjectResult>(As("ApartmentPartner").Result).StatusCode);
            Assert.Equal(403, Assert.IsType<ObjectResult>(As("BrandPartner").Result).StatusCode);
            Assert.Equal(10, As("Admin").Value!.Count);
        }

        [Fact]
        public async Task Controller_detail_is_404_for_a_booking_the_caller_may_not_see()
        {
            var asRavi = WithUser(new KonnetBookingInsightsController(Service()), "ApartmentPartner", "9990000001");
            Assert.IsType<NotFoundResult>((await asRavi.Detail(9, null, default)).Result);
            Assert.Equal("Sunrise", (await asRavi.Detail(6, null, default)).Value!.ApartmentName);
        }

        private static KonnetBookingInsightsController WithUser(KonnetBookingInsightsController c, string role, string? mobile = null)
        {
            var claims = new List<Claim> { new(ClaimTypes.Role, role) };
            if (mobile != null) claims.Add(new Claim(ClaimTypes.MobilePhone, mobile));
            c.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, "test")) } };
            return c;
        }

        // ---- the forecast ----

        [Fact]
        public async Task Forecast_with_enough_history_is_the_plain_weekly_average_and_labelled_as_an_estimate()
        {
            // Sunrise + Lakeview: 5 bookings in the last 8 weeks in 5 different weeks -> 5 / 8 = 0.6 a week, about 3 in 4 weeks.
            var f = (await Service().Forecast(Caller("ApartmentPartner", "9990000001"), Today, null))!;
            Assert.True(f.IsEstimate);
            Assert.True(f.EnoughData);
            Assert.Equal(5, f.BasedOnBookings);
            Assert.Equal(0.6, f.ExpectedPerWeek);
            Assert.Equal(3, f.ExpectedNextFourWeeks);
            Assert.Equal(2, f.AlreadyBookedNextFourWeeks);        // the real upcoming ones, not forecast
            Assert.Contains("Estimate", f.Message);
            Assert.Equal("All 2 apartments", f.Scope);
        }

        [Fact]
        public async Task Forecast_with_too_little_history_gives_no_numbers_only_the_reason()
        {
            var few = new List<Booking> { Book(1, 1, 1, Today.AddDays(-10)), Book(2, 1, 1, Today.AddDays(-9)), Book(3, 1, 1, Today.AddDays(2)) };
            var f = (await Service(few).Forecast(Caller("Admin"), Today, 1))!;
            Assert.True(f.IsEstimate);
            Assert.False(f.EnoughData);
            Assert.Null(f.ExpectedPerWeek);
            Assert.Null(f.ExpectedNextFourWeeks);
            Assert.Equal(1, f.AlreadyBookedNextFourWeeks);
            Assert.Contains("Not enough bookings", f.Message);
            Assert.Contains("2 in the last 8 weeks", f.Message);
        }

        [Fact]
        public void Many_bookings_in_one_week_are_still_too_little_history()
        {
            var burst = Enumerable.Range(0, 9).Select(_ => Today.AddDays(-3)).ToList();
            var f = BookingForecast.Estimate(burst, Today, 0, "x");
            Assert.False(f.EnoughData);
            Assert.Null(f.ExpectedNextFourWeeks);
        }

        [Fact]
        public void Bookings_outside_the_window_and_in_the_future_are_not_counted()
        {
            var dates = new List<DateTime> { Today.AddDays(-57), Today, Today.AddDays(1), Today.AddDays(-56), Today.AddDays(-1) };
            Assert.Equal(2, BookingForecast.Estimate(dates, Today, 0, "x").BasedOnBookings);   // day -56 and day -1
        }
    }
}
