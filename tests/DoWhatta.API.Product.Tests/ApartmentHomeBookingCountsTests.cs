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
    /// <summary>The Apartment Partner's home counts bookings that are still on: Pending and Confirmed, never Cancelled (a decline ends as Cancelled).</summary>
    public class ApartmentHomeBookingCountsTests : IDisposable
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

        public ApartmentHomeBookingCountsTests() => _conn.Open();

        public void Dispose() => _conn.Dispose();

        private DoWhattaProductDBContext Db() =>
            new(new DbContextOptionsBuilder<DoWhattaProductDBContext>().UseSqlite(_conn).Options, new Caller());

        private static Booking Booking(int apartmentId, int day, string status, decimal amount) => new()
        {
            OrganizationId = 1, BrandId = 1, ApartmentId = apartmentId, EventId = 1,
            BookingDate = Today.AddDays(day), TimeSlot = "10:00-12:00", Amount = amount, Status = status
        };

        [Fact]
        public async Task Cancelled_and_declined_bookings_are_not_upcoming_and_add_no_amount()
        {
            using var db = Db();
            db.Database.EnsureCreated();
            db.Add(new Apartments { OrganizationId = 1, ApartmentName = "TEST-Apartment", Address = "a", ContactNumber = "9990000002" });
            db.SaveChanges();
            db.Add(Booking(1, 1, "Confirmed", 150));
            db.Add(Booking(1, 2, "Cancelled", 150));   // declined by the partner
            db.Add(Booking(1, 3, "Cancelled", 150));   // cancelled by the brand
            db.Add(Booking(1, 4, "Pending", 200));
            db.SaveChanges();

            var service = new KonnetHomeService(new FieldPartnerRepository(db), new PartnerTaskRepository(db), new ApartmentsRepository(db),
                new ApartmentAvailabilityRepository(db), new BookingRepository(db), new BrandRepository(db), new EventRepository(db));
            var caller = KonnetCaller.From(new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.MobilePhone, "9990000002"), new Claim(ClaimTypes.Role, KonnetCaller.ApartmentPartner)], "test")));

            var home = await service.ApartmentPartner(caller, Today);

            Assert.Equal(2, home.Summary.UpcomingBookings);
            Assert.Equal(1, home.Summary.PendingBookings);
            Assert.Equal(350m, home.Summary.UpcomingAmount);
            Assert.All(home.UpcomingBookings, b => Assert.NotEqual("Cancelled", b.Status));
            Assert.Equal(2, home.UpcomingBookings.Count);
        }
    }
}
