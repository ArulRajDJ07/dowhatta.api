using System.Security.Claims;
using DoWhatta.API.Product.Apps.Konnet.Features.Home;
using DoWhatta.API.Product.Data;
using DoWhatta.API.Product.Data.Konnet.Repositories;
using DoWhatta.Platform.Core.Common;
using DoWhatta.Platform.Entities;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Primitives;
using Xunit;

namespace DoWhatta.API.Product.Tests
{
    /// <summary>Home cards, groups 2 and 3: up-next task, next booking, earnings, calendar, weekly bookings and idle partners.</summary>
    public class HomeCardsTests : IDisposable
    {
        private sealed class Caller : IUserContextProvider
        {
            public Dictionary<string, StringValues> Headers => new();
            public UserIdentity GetUserIdentity() => new(1, "u@example.com");
            public long? OrganizationId => 1;
            public string? CorrelationId => null;
        }

        private static readonly DateTime Today = new(2026, 12, 29, 0, 0, 0, DateTimeKind.Utc);
        private static readonly DateTime NowUtc = new(2026, 12, 29, 12, 0, 0, DateTimeKind.Utc);
        private readonly SqliteConnection _conn = new("DataSource=:memory:");

        public HomeCardsTests() => _conn.Open();
        public void Dispose() => _conn.Dispose();

        private DoWhattaProductDBContext Db()
        {
            var db = new DoWhattaProductDBContext(new DbContextOptionsBuilder<DoWhattaProductDBContext>().UseSqlite(_conn).Options, new Caller());
            db.Database.EnsureCreated();
            return db;
        }

        private static KonnetHomeService Service(DoWhattaProductDBContext db) =>
            new(new FieldPartnerRepository(db), new PartnerTaskRepository(db), new ApartmentsRepository(db),
                new ApartmentAvailabilityRepository(db), new BookingRepository(db), new BrandRepository(db), new EventRepository(db));

        private static KonnetCaller CallerOf(string mobile, string role) => KonnetCaller.From(new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.MobilePhone, mobile), new Claim(ClaimTypes.Role, role)], "test")));

        private static FieldPartner Partner(string name, string mobile, string approval) => new()
        {
            OrganizationId = 1, FullName = name, MobileNumber = mobile, ApprovalStatus = approval, City = "TestCity",
            Gender = "x", CurrentAddress = "x", Pincode = "1", VehicleType = "Bike", VehicleNumber = "x", DriversLicenseNumber = "x",
            ProfilePhoto = "", AadharFront = "", AadharBack = "", DrivingLicense = "", AccountHolderName = "x", BankName = "x",
            AccountNumber = "x", IFSCCode = "x", EmergencyContactNumber = "x"
        };

        private static PartnerTask Task(int partnerId, string status, TimeSpan start) => new()
        {
            OrganizationId = 1, FieldPartnerId = partnerId, Title = "Visit", TaskType = "Visit", ScheduledDate = Today, StartTime = start, Status = status
        };

        private static int _slot;
        private static Booking B(int apt, int day, string status, decimal amount, int brand = 1) => new()
        { OrganizationId = 1, BrandId = brand, ApartmentId = apt, EventId = 1, BookingDate = Today.AddDays(day), TimeSlot = "slot-" + ++_slot, Amount = amount, Status = status };

        [Fact]
        public async Task Field_home_up_next_has_when_place_and_the_apartments_contact()
        {
            using var db = Db();
            db.Add(Partner("P", "9990000001", ApprovalStatuses.Approved));
            db.Add(new Apartments { OrganizationId = 1, ApartmentName = "Heights", Address = "a", ContactPerson = "Manager", ContactNumber = "9990000007" });
            db.SaveChanges();
            db.Add(new PartnerTask { OrganizationId = 1, FieldPartnerId = 1, ApartmentId = 1, Title = "Verify", TaskType = "Visit", Address = "12 Road", ScheduledDate = Today, StartTime = new TimeSpan(10, 30, 0), Status = "Pending" });
            db.SaveChanges();

            var home = await Service(db).FieldPartner(CallerOf("9990000001", KonnetCaller.FieldPartner), Today);

            var card = Assert.Single(home.NextUp!);
            Assert.Equal("Today · 10:30", card.When);
            Assert.Equal("12 Road", card.Place);
            Assert.Equal("Heights", card.ApartmentName);
            Assert.Equal("9990000007", card.ContactNumber);
            Assert.Null(card.Latitude);   // no coordinates on this task or apartment
            Assert.Equal("12 Road", card.MapQuery);   // so Navigate falls back to the address
        }

        [Fact]
        public async Task Field_home_up_next_is_empty_without_a_task()
        {
            using var db = Db();
            db.Add(Partner("P", "9990000001", ApprovalStatuses.Approved));
            db.SaveChanges();
            Assert.Empty((await Service(db).FieldPartner(CallerOf("9990000001", KonnetCaller.FieldPartner), Today)).NextUp!);
        }

        [Fact]
        public async Task Brand_home_next_booking_is_the_soonest_live_one_with_its_cancel_flag()
        {
            using var db = Db();
            db.Add(new Brand { OrganizationId = 1, BrandName = "B", Industry = "x", ContactName = "c", Email = "b@example.com", Phone = "9990000003", Status = "Approved" });
            db.Add(new Apartments { OrganizationId = 1, ApartmentName = "Heights", Address = "a", ContactNumber = "9990000005" });
            db.SaveChanges();
            db.Add(B(1, 5, "Confirmed", 300));
            db.Add(B(1, 2, "Cancelled", 100));
            db.Add(B(1, 3, "Pending", 200));
            db.SaveChanges();

            var home = await Service(db).BrandPartner(CallerOf("9990000003", KonnetCaller.BrandPartner), Today);

            var next = Assert.Single(home.NextBooking!);
            Assert.Equal(200m, next.Amount);
            Assert.True(next.CanCancel);
        }

        [Fact]
        public async Task Apartment_earnings_count_confirmed_by_month_and_upcoming_from_today()
        {
            using var db = Db();
            db.Add(new Apartments { OrganizationId = 1, ApartmentName = "Mine", Address = "a", ContactNumber = "9990000005" });
            db.Add(new Apartments { OrganizationId = 1, ApartmentName = "Other", Address = "a", ContactNumber = "9990000009" });
            db.SaveChanges();
            db.Add(B(1, 1, "Confirmed", 100));     // this month (29 Dec + 1 = 30 Dec)
            db.Add(B(1, 2, "Pending", 50));        // upcoming, not earned
            db.Add(B(1, -3, "Confirmed", 400));    // 26 Dec, this month, past
            db.Add(B(1, -40, "Confirmed", 700));   // 19 Nov: last month
            db.Add(B(1, 1, "Cancelled", 999));     // adds nothing
            db.Add(B(2, 1, "Confirmed", 5000));    // somebody else's apartment
            db.SaveChanges();

            var e = (await Service(db).ApartmentPartner(CallerOf("9990000005", KonnetCaller.ApartmentPartner), Today)).Earnings!;

            Assert.Equal(500m, e.ThisMonth);
            Assert.Equal(700m, e.LastMonth);
            Assert.Equal(150m, e.Upcoming);
        }

        [Fact]
        public async Task Calendar_marks_booked_pending_and_free_days_and_skips_cancelled()
        {
            using var db = Db();
            db.Add(new Apartments { OrganizationId = 1, ApartmentName = "Mine", Address = "a", ContactNumber = "9990000005" });
            db.SaveChanges();
            db.Add(B(1, 0, "Confirmed", 100));
            db.Add(B(1, 0, "Pending", 100));
            db.Add(B(1, 1, "Pending", 100));
            db.Add(B(1, 2, "Cancelled", 100));
            db.Add(B(1, 20, "Confirmed", 100));    // outside 14 days
            db.SaveChanges();
            var svc = new KonnetCalendarService(new ApartmentsRepository(db), new BookingRepository(db));

            var days = (await svc.ApartmentPartner(CallerOf("9990000005", KonnetCaller.ApartmentPartner), Today, 14))!;

            Assert.Equal(14, days.Count);
            Assert.Equal("booked", days[0].Status);
            Assert.Equal("1 booked, 1 pending", days[0].Label);
            Assert.Equal("pending", days[1].Status);
            Assert.Equal("free", days[2].Status);
            Assert.NotEqual("Free", days[2].Label);   // the strip already says Free once, as the status
            Assert.Equal("2026-12-29", days[0].Date);
            Assert.Equal(31, (await svc.ApartmentPartner(CallerOf("9990000005", KonnetCaller.ApartmentPartner), Today, 500))!.Count);
        }

        [Fact]
        public async Task Admin_week_counts_and_idle_partners()
        {
            using var db = Db();
            db.Add(Partner("Busy", "9990000001", ApprovalStatuses.Approved));
            db.Add(Partner("Idle", "9990000002", ApprovalStatuses.Approved));
            db.Add(Partner("NotApproved", "9990000004", ApprovalStatuses.Pending));
            db.SaveChanges();
            db.Add(Task(1, "Pending", new TimeSpan(15, 0, 0)));
            db.Add(B(1, 1, "Confirmed", 300));
            db.Add(B(1, 6, "Pending", 100));
            db.Add(B(1, 8, "Confirmed", 900));     // beyond the week
            db.Add(B(1, 2, "Cancelled", 500));
            db.SaveChanges();

            var home = await Service(db).Admin(Today, default, NowUtc);

            Assert.Equal(new AdminBookingsWeek(1, 1, 300m), home.Bookings);
            Assert.Equal(["Idle"], home.IdlePartners!.Select(p => p.FullName).ToArray());
        }

        [Fact]
        public void Map_query_prefers_coordinates_then_the_task_address_then_the_apartments()
        {
            var apt = new Apartments { ApartmentName = "A", Address = "5 Lake Rd", City = "Madurai", Pincode = "625001", Latitude = 9.9m, Longitude = 78.1m };
            Assert.Equal("9.9,78.1", KonnetHomeService.MapQuery(new PartnerTask { Address = "x" }, apt));
            Assert.Equal("13.5,80.5", KonnetHomeService.MapQuery(new PartnerTask { Latitude = 13.5m, Longitude = 80.5m }, apt));
            apt.Latitude = null; apt.Longitude = null;
            Assert.Equal("12 Road", KonnetHomeService.MapQuery(new PartnerTask { Address = " 12 Road " }, apt));
            Assert.Equal("5 Lake Rd, Madurai, 625001", KonnetHomeService.MapQuery(new PartnerTask(), apt));
            Assert.Null(KonnetHomeService.MapQuery(new PartnerTask(), null));
        }
    }
}
