using System.Linq.Expressions;
using System.Security.Claims;
using AutoMapper;
using DoWhatta.API.Product.Apps.Konnet.Features.Bookings;
using DoWhatta.API.Product.Apps.Konnet.Features.Home;
using DoWhatta.API.Product.Controllers.Konnet;
using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;
using DoWhatta.Platform.Data.Base;
using DoWhatta.Platform.DTO.Features.Bookings.Models;
using DoWhatta.Platform.Entities;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace DoWhatta.API.Product.Tests
{
    public class BookingSafetyTests
    {
        private class Repo<T>(List<T> rows) where T : BaseEntity
        {
            public Task<T> FindByIdAsync(long id, CancellationToken c = default) => Task.FromResult(rows.First(r => r.Id == id));
            public Task<IEnumerable<T>> FindAllAsync(Expression<Func<T, bool>> e, CancellationToken c = default) => Task.FromResult(rows.Where(e.Compile()));
            public Task<IEnumerable<T>> FindAllAsync(CancellationToken c = default) => Task.FromResult<IEnumerable<T>>(rows);
            public Task<T> FindorAddSync(Expression<Func<T, bool>> e, T p, CancellationToken c = default) => throw new NotSupportedException();
            public Task<T> AddAsync(T p, CancellationToken c = default) { p.Id = rows.Count + 1; rows.Add(p); return Task.FromResult(p); }
            public Task<T> UpdateAsync(T p, CancellationToken c = default) => Task.FromResult(p);
            public Task DeleteAsync(T p, CancellationToken c = default) => Task.CompletedTask;
        }
        private sealed class BookingRepo(List<Booking> r) : Repo<Booking>(r), IBookingRepository { }
        private sealed class AptRepo(List<Apartments> r) : Repo<Apartments>(r), IApartmentsRepository { }
        private sealed class BrandRepo(List<Brand> r) : Repo<Brand>(r), IBrandRepository { }
        private sealed class EventRepo(List<Event> r) : Repo<Event>(r), IEventRepository { public Task<int> AddRangeAsync(ICollection<Event> e) => Task.FromResult(0); }

        private sealed class Home(List<Apartments> listed) : IKonnetHomeService
        {
            public Task<List<Apartments>> ListedApartments(CancellationToken ct = default) => Task.FromResult(listed);
            public Task<FieldPartnerHome> FieldPartner(KonnetCaller c, DateTime d, CancellationToken ct = default) => throw new NotSupportedException();
            public Task<ApartmentPartnerHome> ApartmentPartner(KonnetCaller c, DateTime d, CancellationToken ct = default) => throw new NotSupportedException();
            public Task<AdminHome> Admin(DateTime d, CancellationToken ct = default) => throw new NotSupportedException();
            public Task<BrandPartnerHome> BrandPartner(KonnetCaller c, DateTime d, CancellationToken ct = default) => throw new NotSupportedException();
            public Task<FieldPartner?> FindFieldPartner(KonnetCaller c, CancellationToken ct = default) => throw new NotSupportedException();
            public Task<List<HomeTask>> MyTasks(KonnetCaller c, CancellationToken ct = default) => throw new NotSupportedException();
            public Task<List<HomeTask>> MyTasksFor(int id, CancellationToken ct = default) => throw new NotSupportedException();
            public Task<List<HomeBooking>> MyBookings(KonnetCaller c, CancellationToken ct = default) => throw new NotSupportedException();
            public Task<List<Apartments>> MyApartments(KonnetCaller c, CancellationToken ct = default) => throw new NotSupportedException();
        }

        private sealed class Bus(List<Booking> rows, IMapper mapper, bool clash = false) : IMediator
        {
            public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken ct = default)
            {
                if (clash) throw new Microsoft.EntityFrameworkCore.DbUpdateException("save", new Exception("Cannot insert duplicate key row ... UX_Booking_LiveSlot"));
                var r = ((AddBookingCommand)(object)request).Request;
                var b = mapper.Map<Booking>(r); b.Id = rows.Count + 1; rows.Add(b);
                return Task.FromResult((TResponse)(object)mapper.Map<BookingResponse>(b));
            }
            public Task<object?> Send(object request, CancellationToken ct = default) => throw new NotSupportedException();
            public IAsyncEnumerable<TResponse> CreateStream<TResponse>(IStreamRequest<TResponse> r, CancellationToken ct = default) => throw new NotSupportedException();
            public IAsyncEnumerable<object?> CreateStream(object r, CancellationToken ct = default) => throw new NotSupportedException();
            public Task Publish(object n, CancellationToken ct = default) => Task.CompletedTask;
            public Task Publish<TNotification>(TNotification n, CancellationToken ct = default) where TNotification : INotification => Task.CompletedTask;
            public Task Send<TRequest>(TRequest r, CancellationToken ct = default) where TRequest : IRequest => Task.CompletedTask;
        }

        private static readonly DateTime Soon = DateTime.UtcNow.Date.AddDays(3);

        private static (BookingController c, List<Booking> bookings) Make(string mobile, string role, List<Booking>? shared = null, bool clash = false, string? brandStatus = null, Microsoft.Extensions.Configuration.IConfiguration? config = null)
        {
            var bookings = shared ?? new List<Booking>();
            string[] roles = [role];
            var apts = new List<Apartments> { new() { Id = 5, ApartmentName = "Sky", Address = "x", ContactNumber = "9990000002", BookingCharges = 2500 } };
            var brands = new List<Brand>
            {
                new() { Id = 1, BrandName = "Mine", Phone = "9990000001", Status = brandStatus },
                new() { Id = 2, BrandName = "Other", Phone = "9990000009" },
            };
            var events = new List<Event> { new() { Id = 7, EventName = "Fair", Category = "x" } };
            var mapper = new MapperConfiguration(c => c.AddProfile<BookingMapper>(), Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance).CreateMapper();
            var c = new BookingController(new Bus(bookings, mapper, clash), new Home(apts), new BookingRepo(bookings), new AptRepo(apts), new BrandRepo(brands), new EventRepo(events), mapper, config);
            var claims = roles.Select(r => new Claim(ClaimTypes.Role, r)).Append(new Claim(ClaimTypes.MobilePhone, mobile));
            c.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, "t")) } };
            return (c, bookings);
        }

        // ---- Confirm and decline: the apartment's own partner, or Admin ----
        private static Booking Pend(string status = "Pending", int daysAhead = 3) =>
            new() { Id = 1, ApartmentId = 5, BrandId = 1, EventId = 7, BookingDate = DateTime.UtcNow.Date.AddDays(daysAhead), TimeSlot = "10:00-12:00", Amount = 2500, Status = status };

        [Theory]
        [InlineData("9990000002", "ApartmentPartner")]
        [InlineData("9990000050", "Admin")]
        public async Task The_apartments_partner_and_admin_can_confirm_a_pending_booking(string mobile, string role)
        {
            var rows = new List<Booking> { Pend() };
            var (c, _) = Make(mobile, role, rows);
            Assert.Equal("Confirmed", (await c.Confirm(1, default)).Value!.Status);
            Assert.Equal("Confirmed", rows[0].Status);
            Assert.Equal("Confirmed", (await c.Confirm(1, default)).Value!.Status);   // again: no-op
        }

        [Theory]
        [InlineData("9990000001", "BrandPartner")]      // the brand that asked
        [InlineData("9990000003", "ApartmentPartner")]  // another apartment's partner
        [InlineData("9990000002", "FieldPartner")]      // right number, wrong role
        public async Task Nobody_else_can_confirm_or_decline(string mobile, string role)
        {
            var rows = new List<Booking> { Pend() };
            var (c, _) = Make(mobile, role, rows);
            Assert.Equal(403, Assert.IsAssignableFrom<ObjectResult>((await c.Confirm(1, default)).Result).StatusCode);
            Assert.Equal(403, Assert.IsAssignableFrom<ObjectResult>((await c.Decline(1, default)).Result).StatusCode);
            Assert.Equal("Pending", rows[0].Status);
        }

        [Fact]
        public async Task Declining_cancels_without_a_charge_and_frees_the_slot()
        {
            var rows = new List<Booking> { Pend() };
            var (c, _) = Make("9990000002", "ApartmentPartner", rows);
            Assert.Equal("Cancelled", (await c.Decline(1, default)).Value!.Status);
            Assert.Equal(0m, rows[0].CancellationCharge);
            Assert.Equal("Cancelled", (await c.Decline(1, default)).Value!.Status);   // again: no-op
            var (brand, _) = Make("9990000001", "BrandPartner", rows);
            Assert.NotNull((await brand.Create(Req(rows[0].BookingDate), default)).Value);   // the slot is free again
        }

        [Fact]
        public async Task A_confirmed_booking_cannot_be_declined_and_a_cancelled_one_cannot_be_confirmed()
        {
            var confirmed = new List<Booking> { Pend("Confirmed") };
            var (c1, _) = Make("9990000002", "ApartmentPartner", confirmed);
            Assert.Equal(409, Assert.IsAssignableFrom<ObjectResult>((await c1.Decline(1, default)).Result).StatusCode);
            Assert.Equal("Confirmed", confirmed[0].Status);

            var cancelled = new List<Booking> { Pend("Cancelled") };
            var (c2, _) = Make("9990000002", "ApartmentPartner", cancelled);
            Assert.Equal(409, Assert.IsAssignableFrom<ObjectResult>((await c2.Confirm(1, default)).Result).StatusCode);
            Assert.Equal("Cancelled", cancelled[0].Status);
        }

        [Fact]
        public async Task A_past_request_can_be_declined_but_not_confirmed_and_a_missing_one_is_404()
        {
            var rows = new List<Booking> { Pend(daysAhead: -2) };
            var (c, _) = Make("9990000002", "ApartmentPartner", rows);
            Assert.Equal(409, Assert.IsAssignableFrom<ObjectResult>((await c.Confirm(1, default)).Result).StatusCode);
            Assert.Equal("Pending", rows[0].Status);
            Assert.Equal("Cancelled", (await c.Decline(1, default)).Value!.Status);
            Assert.IsType<NotFoundResult>((await c.Confirm(99, default)).Result);
        }

        [Fact]
        public void The_buttons_follow_the_same_rules_as_the_endpoints()
        {
            var today = new DateTime(2026, 12, 26);
            Assert.True(BookingResponseRules.CanConfirm("Pending", today, today));
            Assert.False(BookingResponseRules.CanConfirm("Pending", today.AddDays(-1), today));
            Assert.False(BookingResponseRules.CanConfirm("Confirmed", today, today));
            Assert.True(BookingResponseRules.CanDecline(" pending "));
            Assert.False(BookingResponseRules.CanDecline("Confirmed"));
            Assert.False(BookingResponseRules.CanDecline("Cancelled"));
        }

        private static AddBookingRequest Req(DateTime? date = null, int apartment = 5, string slot = "10:00-12:00") => new()
        {
            BrandId = 2, ApartmentId = apartment, EventId = 7, BookingDate = date ?? Soon, TimeSlot = slot, Amount = 0, Status = "Confirmed",
        };

        [Theory]
        [InlineData("Pending")]
        [InlineData("Rejected")]
        public async Task A_brand_that_is_not_approved_cannot_book(string status)
        {
            var (c, bookings) = Make("9990000001", "BrandPartner", brandStatus: status);
            var result = await c.Create(Req(), default);
            Assert.Equal(403, Assert.IsType<ObjectResult>(result.Result).StatusCode);
            Assert.Empty(bookings);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("Approved")]
        [InlineData("Active")]
        public async Task Brands_with_no_status_or_another_status_still_book(string? status)
        {
            var (c, bookings) = Make("9990000001", "BrandPartner", brandStatus: status);
            Assert.NotNull((await c.Create(Req(), default)).Value);
            Assert.Single(bookings);
        }

        [Fact]
        public async Task Brand_partner_books_as_self_with_server_amount_and_pending_status()
        {
            var (c, rows) = Make("9990000001", "BrandPartner");
            var r = await c.Create(Req(), default);
            Assert.NotNull(r.Value);
            Assert.Equal(1, rows[0].BrandId);
            Assert.Equal(2500, rows[0].Amount);
            Assert.Equal("Pending", rows[0].Status);
        }

        [Fact]
        public async Task Double_booking_past_dates_and_unlisted_apartments_are_refused()
        {
            var (c, rows) = Make("9990000001", "BrandPartner");
            await c.Create(Req(), default);
            Assert.Equal(409, Assert.IsAssignableFrom<ObjectResult>((await c.Create(Req(slot: " 10:00-12:00 "), default)).Result).StatusCode);
            Assert.Equal(400, Assert.IsAssignableFrom<ObjectResult>((await c.Create(Req(DateTime.UtcNow.Date.AddDays(-1), slot: "other"), default)).Result).StatusCode);
            Assert.Equal(400, Assert.IsAssignableFrom<ObjectResult>((await c.Create(Req(apartment: 99, slot: "x"), default)).Result).StatusCode);
            Assert.Single(rows);
            rows[0].Status = "Cancelled";
            Assert.NotNull((await c.Create(Req(), default)).Value);
        }

        [Fact]
        public async Task Caller_without_a_brand_cannot_book_but_admin_can_name_one()
        {
            var (c, _) = Make("9990000077", "BrandPartner");
            Assert.Equal(403, Assert.IsAssignableFrom<ObjectResult>((await c.Create(Req(), default)).Result).StatusCode);
            var (admin, rows) = Make("9990000077", "Admin");
            await admin.Create(Req(), default);
            Assert.Equal(2, rows[0].BrandId);
        }

        [Fact]
        public async Task Only_admin_or_the_apartment_partner_can_change_status_and_nothing_else_changes()
        {
            var (c, rows) = Make("9990000001", "BrandPartner");
            await c.Create(Req(), default);
            var change = Req(); change.Status = "Confirmed"; change.Amount = 1;
            Assert.Equal(403, Assert.IsAssignableFrom<ObjectResult>((await c.Update(1, change, default)).Result).StatusCode);

            var (owner, _) = Make("9990000002", "ApartmentPartner", rows);
            var ok = await owner.Update(1, change, default);
            Assert.Equal("Confirmed", ok.Value!.Status);
            Assert.Equal(2500, rows[0].Amount);
            Assert.Equal(1, rows[0].BrandId);
        }
    
        [Fact]
        public void Create_body_without_status_amount_or_brand_passes_model_validation()
        {
            var body = new AddBookingRequest { ApartmentId = 5, EventId = 7, BookingDate = Soon, TimeSlot = "10:00-12:00" };
            var errors = new List<System.ComponentModel.DataAnnotations.ValidationResult>();
            Assert.True(System.ComponentModel.DataAnnotations.Validator.TryValidateObject(body, new(body), errors, true), string.Join(";", errors.Select(e => e.ErrorMessage)));
        }

        [Fact]
        public async Task Brand_partner_can_create_without_status_amount_or_brand()
        {
            var (c, rows) = Make("9990000001", "BrandPartner");
            var r = await c.Create(new AddBookingRequest { ApartmentId = 5, EventId = 7, BookingDate = Soon, TimeSlot = "9-10" }, default);
            Assert.NotNull(r.Value);
            Assert.Equal("Pending", rows[0].Status);
        }

        [Fact]
        public async Task Update_without_status_is_refused()
        {
            var (c, _) = Make("9990000001", "Admin");
            Assert.Equal(400, Assert.IsAssignableFrom<ObjectResult>((await c.Update(1, new AddBookingRequest(), default)).Result).StatusCode);
        }
    
        [Fact]
        public async Task A_clash_caught_by_the_unique_index_returns_409()
        {
            var (c, _) = Make("9990000001", "BrandPartner", clash: true);
            Assert.Equal(409, Assert.IsAssignableFrom<ObjectResult>((await c.Create(Req(), default)).Result).StatusCode);
        }

        // ---- brand cancels its own booking ----------------------------------------------------------------

        private static Booking Row(int brand, string status) => new() { Id = 1, BrandId = brand, ApartmentId = 5, EventId = 7, BookingDate = Soon, TimeSlot = "10:00-12:00", Amount = 2500, Status = status };

        [Fact]
        public async Task A_brand_cancels_its_own_pending_booking_and_nothing_else_changes()
        {
            var rows = new List<Booking> { Row(1, "Pending") };
            var (c, _) = Make("9990000001", "BrandPartner", rows);
            var r = await c.Cancel(1, default);
            Assert.Null(r.Result);
            Assert.Equal("Cancelled", rows[0].Status);
            Assert.Equal(2500, rows[0].Amount);
            Assert.Equal(1, rows[0].BrandId);
        }

        [Fact]
        public async Task A_brand_may_cancel_an_accepted_booking_too_and_a_cancelled_one_stays_cancelled()
        {
            var rows = new List<Booking> { Row(1, "Confirmed") };
            var (c, _) = Make("9990000001", "BrandPartner", rows);
            Assert.Null((await c.Cancel(1, default)).Result);
            Assert.Equal("Cancelled", rows[0].Status);
            Assert.Null((await c.Cancel(1, default)).Result);
            Assert.Equal("Cancelled", rows[0].Status);
        }

        [Fact]
        public async Task Another_brand_and_the_apartment_partner_cannot_use_the_brand_cancel()
        {
            var rows = new List<Booking> { Row(2, "Pending") };
            var (brand, _) = Make("9990000001", "BrandPartner", rows);       // brand 1 asks for brand 2's booking
            Assert.Equal(403, Assert.IsAssignableFrom<ObjectResult>((await brand.Cancel(1, default)).Result).StatusCode);
            var (apartment, _) = Make("9990000002", "ApartmentPartner", rows);
            Assert.Equal(403, Assert.IsAssignableFrom<ObjectResult>((await apartment.Cancel(1, default)).Result).StatusCode);
            Assert.Equal("Pending", rows[0].Status);
        }

        [Fact]
        public async Task Admin_may_cancel_any_booking_and_a_missing_one_is_404()
        {
            var rows = new List<Booking> { Row(2, "Confirmed") };
            var (admin, _) = Make("9990000003", "Admin", rows);
            Assert.Null((await admin.Cancel(1, default)).Result);
            Assert.Equal("Cancelled", rows[0].Status);
            Assert.IsType<NotFoundResult>((await admin.Cancel(99, default)).Result);
        }

        [Fact]
        public async Task A_booking_whose_date_has_passed_cannot_be_cancelled_by_the_brand_but_Admin_may()
        {
            var old = Row(1, "Confirmed"); old.BookingDate = DateTime.UtcNow.Date.AddDays(-2);
            var rows = new List<Booking> { old };
            var (brand, _) = Make("9990000001", "BrandPartner", rows);
            Assert.Equal(409, Assert.IsAssignableFrom<ObjectResult>((await brand.Cancel(1, default)).Result).StatusCode);
            Assert.Equal("Confirmed", rows[0].Status);
            var (admin, _) = Make("9990000003", "Admin", rows);
            Assert.Null((await admin.Cancel(1, default)).Result);
        }

        [Fact]
        public void Today_follows_the_configured_zone_and_falls_back_to_utc()
        {
            var lateUtc = new DateTime(2026, 12, 24, 20, 0, 0, DateTimeKind.Utc);          // 01:30 on the 25th in India
            Assert.Equal(new DateTime(2026, 12, 25), DoWhatta.API.Product.Apps.Konnet.Features.Bookings.BookingClock.Today("Asia/Kolkata", lateUtc));
            Assert.Equal(new DateTime(2026, 12, 24), DoWhatta.API.Product.Apps.Konnet.Features.Bookings.BookingClock.Today(null, lateUtc));
            Assert.Equal(new DateTime(2026, 12, 24), DoWhatta.API.Product.Apps.Konnet.Features.Bookings.BookingClock.Today("No/Such_Zone", lateUtc));
        }

        private static Microsoft.Extensions.Configuration.IConfiguration Cfg() => Microsoft.Extensions.Configuration.MemoryConfigurationBuilderExtensions.AddInMemoryCollection(new Microsoft.Extensions.Configuration.ConfigurationBuilder(), new Dictionary<string, string?>
        {
            ["Booking:TimeZone"] = "UTC", ["Booking:Cancellation:FreeUntilHoursBefore"] = "48", ["Booking:Cancellation:ChargePercent"] = "50",
        }).Build();

        [Fact]
        public async Task A_late_cancel_by_the_brand_records_the_charge_and_an_early_one_records_none()
        {
            var late = Row(1, "Confirmed"); late.BookingDate = DateTime.UtcNow.Date.AddDays(1); late.TimeSlot = "23:59-23:59";
            var early = Row(1, "Confirmed"); early.Id = 2; early.BookingDate = DateTime.UtcNow.Date.AddDays(10);
            var rows = new List<Booking> { late, early };
            var (c, _) = Make("9990000001", "BrandPartner", rows, config: Cfg());
            Assert.Null((await c.Cancel(1, default)).Result);
            Assert.Null((await c.Cancel(2, default)).Result);
            Assert.Equal(1250m, late.CancellationCharge);
            Assert.Equal(0m, early.CancellationCharge);
        }

        [Fact]
        public async Task Admin_cancelling_for_a_brand_waives_the_charge()
        {
            var b = Row(1, "Confirmed"); b.BookingDate = DateTime.UtcNow.Date.AddDays(1); b.TimeSlot = "23:59-23:59";
            var (admin, _) = Make("9990000003", "Admin", new List<Booking> { b }, config: Cfg());
            await admin.Cancel(1, default);
            Assert.Equal(0m, b.CancellationCharge);
        }
    }
}
