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
    /// <summary>The first group of Home improvements: the Admin's attention list, booking requests on the Apartment Partner home, and approval notices.</summary>
    public class HomeAttentionAndRequestsTests : IDisposable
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

        public HomeAttentionAndRequestsTests() => _conn.Open();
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

        [Fact]
        public async Task Admin_attention_lists_only_what_is_waiting_most_urgent_first()
        {
            using var db = Db();
            db.Add(Partner("Waiting", "9990000001", ApprovalStatuses.Pending));
            db.Add(Partner("Approved", "9990000002", ApprovalStatuses.Approved));
            db.Add(new Brand { OrganizationId = 1, BrandName = "B", Industry = "x", ContactName = "c", Email = "b@example.com", Phone = "9990000003", Status = "Pending" });
            db.SaveChanges();
            db.Add(Task(2, "Pending", new TimeSpan(9, 0, 0)));      // 9:00 has passed at 12:00 UTC: overdue
            db.Add(Task(2, "Pending", new TimeSpan(15, 0, 0)));     // later today: not overdue
            db.Add(Task(2, "In Progress", new TimeSpan(8, 0, 0)));  // under way: not overdue
            db.Add(Task(2, "Completed", new TimeSpan(7, 0, 0)));    // done: not overdue
            db.SaveChanges();

            var home = await Service(db).Admin(Today, default, NowUtc);

            Assert.Equal(["overdueTasks", "partnerApprovals", "brandApprovals"], home.Attention!.Select(a => a.Key).ToArray());
            Assert.Equal("danger", home.Attention![0].Severity);
            Assert.Equal(1, home.Attention![0].Count);
            Assert.All(home.Attention!, a => Assert.False(string.IsNullOrWhiteSpace(a.Route)));
        }

        [Fact]
        public async Task Admin_attention_is_empty_when_nothing_waits()
        {
            using var db = Db();
            var home = await Service(db).Admin(Today, default, NowUtc);
            Assert.Empty(home.Attention!);
        }

        [Fact]
        public async Task Admin_attention_counts_a_request_unanswered_for_more_than_a_day_but_not_a_fresh_one()
        {
            using var db = Db();
            db.Add(new Booking { OrganizationId = 1, BrandId = 1, ApartmentId = 1, EventId = 1, BookingDate = Today.AddDays(3), TimeSlot = "10-12", Amount = 100, Status = "Pending", CreatedAt = NowUtc.AddHours(-30) });
            db.Add(new Booking { OrganizationId = 1, BrandId = 1, ApartmentId = 1, EventId = 1, BookingDate = Today.AddDays(4), TimeSlot = "10-12", Amount = 100, Status = "Pending", CreatedAt = NowUtc.AddHours(-2) });
            db.SaveChanges();

            var home = await Service(db).Admin(Today, default, NowUtc);

            var stale = Assert.Single(home.Attention!, a => a.Key == "staleBookings");
            Assert.Equal(1, stale.Count);
        }

        [Fact]
        public async Task Apartment_home_requests_are_the_pending_ones_with_confirm_and_decline()
        {
            using var db = Db();
            db.Add(new Apartments { OrganizationId = 1, ApartmentName = "Mine", Address = "a", ContactNumber = "9990000005" });
            db.SaveChanges();
            db.Add(new Booking { OrganizationId = 1, BrandId = 1, ApartmentId = 1, EventId = 1, BookingDate = Today.AddDays(2), TimeSlot = "10-12", Amount = 100, Status = "Pending" });
            db.Add(new Booking { OrganizationId = 1, BrandId = 1, ApartmentId = 1, EventId = 1, BookingDate = Today.AddDays(3), TimeSlot = "10-12", Amount = 100, Status = "Confirmed" });
            db.SaveChanges();

            var home = await Service(db).ApartmentPartner(CallerOf("9990000005", KonnetCaller.ApartmentPartner), Today);

            var request = Assert.Single(home.Requests!);
            Assert.Equal("Pending", request.Status);
            Assert.True(request.CanConfirm);
            Assert.True(request.CanDecline);
            Assert.Equal(2, home.UpcomingBookings.Count);
            Assert.False(home.UpcomingBookings.Single(b => b.Status == "Confirmed").CanConfirm);
        }

        [Fact]
        public async Task Field_partner_home_carries_a_notice_until_approved()
        {
            using var db = Db();
            db.Add(Partner("Waiting", "9990000001", ApprovalStatuses.Pending));
            db.Add(Partner("Approved", "9990000002", ApprovalStatuses.Approved));
            db.SaveChanges();

            var waiting = await Service(db).FieldPartner(CallerOf("9990000001", KonnetCaller.FieldPartner), Today);
            var approved = await Service(db).FieldPartner(CallerOf("9990000002", KonnetCaller.FieldPartner), Today);

            Assert.Contains("waiting for approval", waiting.Notice);
            Assert.Null(approved.Notice);
        }

        [Fact]
        public async Task Brand_home_carries_a_notice_until_approved()
        {
            using var db = Db();
            db.Add(new Brand { OrganizationId = 1, BrandName = "P", Industry = "x", ContactName = "c", Email = "b@example.com", Phone = "9990000003", Status = "Pending" });
            db.Add(new Brand { OrganizationId = 1, BrandName = "A", Industry = "x", ContactName = "c", Email = "b@example.com", Phone = "9990000004", Status = "Approved" });
            db.SaveChanges();

            var pending = await Service(db).BrandPartner(CallerOf("9990000003", KonnetCaller.BrandPartner), Today);
            var approved = await Service(db).BrandPartner(CallerOf("9990000004", KonnetCaller.BrandPartner), Today);

            Assert.Contains("waiting for approval", pending.Notice);
            Assert.Null(approved.Notice);
        }
    }
}
