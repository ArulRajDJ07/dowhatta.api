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
    /// <summary>The Brand Partner's home summary: only the signed-in brand's bookings that are still on (Pending, Confirmed), from today.</summary>
    public class BrandHomeSummaryTests : IDisposable
    {
        private sealed class Caller : IUserContextProvider
        {
            public Dictionary<string, StringValues> Headers => new();
            public UserIdentity GetUserIdentity() => new(1, "u@example.com");
            public long? OrganizationId => 1;
            public string? CorrelationId => null;
        }

        private static readonly DateTime Today = new(2026, 12, 27, 0, 0, 0, DateTimeKind.Utc);
        private readonly SqliteConnection _conn = new("DataSource=:memory:");

        public BrandHomeSummaryTests() => _conn.Open();
        public void Dispose() => _conn.Dispose();

        private DoWhattaProductDBContext Db() =>
            new(new DbContextOptionsBuilder<DoWhattaProductDBContext>().UseSqlite(_conn).Options, new Caller());

        private static Booking Booking(int brandId, int day, string status, decimal amount) => new()
        {
            OrganizationId = 1, BrandId = brandId, ApartmentId = brandId, EventId = 1,
            BookingDate = Today.AddDays(day), TimeSlot = "10:00-12:00", Amount = amount, Status = status
        };

        private static KonnetHomeService Service(DoWhattaProductDBContext db) =>
            new(new FieldPartnerRepository(db), new PartnerTaskRepository(db), new ApartmentsRepository(db),
                new ApartmentAvailabilityRepository(db), new BookingRepository(db), new BrandRepository(db), new EventRepository(db));

        private static KonnetCaller BrandCaller(string mobile) => KonnetCaller.From(new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.MobilePhone, mobile), new Claim(ClaimTypes.Role, KonnetCaller.BrandPartner)], "test")));

        [Fact]
        public async Task Counts_pending_and_confirmed_from_today_of_my_brand_only()
        {
            using var db = Db();
            db.Database.EnsureCreated();
            db.Add(new Brand { OrganizationId = 1, BrandName = "TEST-Brand", Industry = "x", ContactName = "c", Email = "b@example.com", Phone = "9990000003" });
            db.Add(new Brand { OrganizationId = 1, BrandName = "Other brand", Industry = "x", ContactName = "c", Email = "b@example.com", Phone = "9990000009" });
            db.SaveChanges();
            db.Add(Booking(1, 1, "Confirmed", 150));
            db.Add(Booking(1, 0, "Confirmed", 100));    // today still counts
            db.Add(Booking(1, 2, "Pending", 200));
            db.Add(Booking(1, 3, "Cancelled", 500));    // cancelled by the brand or declined by the apartment
            db.Add(Booking(1, -1, "Confirmed", 900));   // already past
            db.Add(Booking(2, 1, "Confirmed", 700));    // somebody else's brand
            db.SaveChanges();

            var home = await Service(db).BrandPartner(BrandCaller("9990000003"), Today);

            Assert.Equal(3, home.Summary.UpcomingBookings);
            Assert.Equal(1, home.Summary.Pending);
            Assert.Equal(2, home.Summary.Confirmed);
            Assert.Equal(450m, home.Summary.UpcomingAmount);
        }

        [Fact]
        public async Task A_caller_without_a_brand_gets_zeros()
        {
            using var db = Db();
            db.Database.EnsureCreated();
            db.Add(new Brand { OrganizationId = 1, BrandName = "Other brand", Industry = "x", ContactName = "c", Email = "b@example.com", Phone = "9990000009" });
            db.SaveChanges();
            db.Add(Booking(1, 1, "Confirmed", 700));
            db.SaveChanges();

            var home = await Service(db).BrandPartner(BrandCaller("9990000003"), Today);

            Assert.Equal(new BrandPartnerSummary(0, 0, 0, 0m), home.Summary);
        }
    }
}
