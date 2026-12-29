using System.Security.Claims;
using DoWhatta.API.Product.Apps.Konnet.Features.Home;
using DoWhatta.API.Product.Apps.Konnet.Features.LiveLocation;
using DoWhatta.API.Product.Controllers.Konnet;
using DoWhatta.API.Product.Data;
using DoWhatta.API.Product.Data.Konnet.Repositories;
using DoWhatta.Platform.Core.Common;
using DoWhatta.Platform.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Primitives;
using Xunit;

namespace DoWhatta.API.Product.Tests
{
    /// <summary>The Admin's partner list and partner page: Admin only, no contact details in the list, progress per partner, position only when shared.</summary>
    public class AdminPartnerOverviewTests : IDisposable
    {
        private sealed class Caller(long? org) : IUserContextProvider
        {
            public Dictionary<string, StringValues> Headers => new();
            public UserIdentity GetUserIdentity() => new(1, "u@example.com");
            public long? OrganizationId => org;
            public string? CorrelationId => null;
        }

        private static readonly DateTime Now = new(2026, 12, 24, 10, 0, 0, DateTimeKind.Utc);
        private readonly SqliteConnection _conn = new("DataSource=:memory:");

        public AdminPartnerOverviewTests()
        {
            _conn.Open();
            using var db = Db(1);
            db.Database.EnsureCreated();
            db.Add(Partner("Ravi", "9990000011"));
            db.Add(Partner("Asha", "9990000012"));
            db.SaveChanges();
            db.Add(new PartnerTask { FieldPartnerId = 1, Title = "Flyers", TaskType = "Visit", ScheduledDate = Now.Date, Status = "Completed" });
            db.Add(new PartnerTask { FieldPartnerId = 1, Title = "Survey", TaskType = "Visit", ScheduledDate = Now.Date, Status = "In Progress" });
            db.SaveChanges();
        }

        public void Dispose() => _conn.Dispose();

        private static FieldPartner Partner(string name, string mobile) => new()
        {
            FullName = name, MobileNumber = mobile, DateOfBirth = new DateTime(1990, 1, 1), Gender = "M", CurrentAddress = "a", City = "Pune", Pincode = "1",
            VehicleType = "Bike", VehicleNumber = "v", DriversLicenseNumber = "d", ProfilePhoto = "p", AadharFront = "a", AadharBack = "a", DrivingLicense = "d",
            AccountHolderName = "h", BankName = "b", AccountNumber = "1", IFSCCode = "i", EmergencyContactNumber = "9"
        };

        private DoWhattaProductDBContext Db(long? org) =>
            new(new DbContextOptionsBuilder<DoWhattaProductDBContext>().UseSqlite(_conn).Options, new Caller(org));

        private static (AdminPartnerOverviewService Service, LiveLocationService Live) Build(DoWhattaProductDBContext db)
        {
            var partners = new FieldPartnerRepository(db);
            var tasks = new PartnerTaskRepository(db);
            var live = new LiveLocationService(new FieldPartnerLocationRepository(db), tasks, partners);
            var home = new KonnetHomeService(partners, tasks, new ApartmentsRepository(db), new ApartmentAvailabilityRepository(db),
                new BookingRepository(db), new BrandRepository(db), new EventRepository(db));
            return (new AdminPartnerOverviewService(partners, tasks, home, live), live);
        }

        [Fact]
        public async Task The_list_shows_each_partners_day_and_no_contact_details()
        {
            using var db = Db(1);
            var list = await Build(db).Service.List(Now);
            var ravi = Assert.Single(list, p => p.FullName == "Ravi");
            Assert.Equal(1, ravi.Completed);
            Assert.Equal(2, ravi.Total);
            Assert.Equal(50, ravi.Percent);
            Assert.Equal("Survey", ravi.CurrentTask);
            Assert.Equal("1 of 2 tasks done · On: Survey", ravi.Summary);
            Assert.Equal("No tasks today", list.Single(p => p.FullName == "Asha").Summary);
            Assert.DoesNotContain(typeof(PartnerListItem).GetProperties(), p => p.Name is "MobileNumber" or "AccountNumber" or "IFSCCode");
        }

        [Fact]
        public async Task The_list_carries_each_partners_type_standard_unless_made_trusted()
        {
            using (var db = Db(1))
            {
                (await db.Set<FieldPartner>().FirstAsync(p => p.FullName == "Asha")).PartnerType = "Trusted";
                db.SaveChanges();
            }
            using var read = Db(1);
            var list = await Build(read).Service.List(Now);
            Assert.Equal("Standard", list.Single(p => p.FullName == "Ravi").PartnerType);
            Assert.Equal("Trusted", list.Single(p => p.FullName == "Asha").PartnerType);
        }

        [Fact]
        public async Task Another_organization_sees_no_partners()
        {
            using var db = Db(2);
            Assert.Empty(await Build(db).Service.List(Now));
        }

        [Fact]
        public async Task A_position_is_on_the_page_only_when_shared_and_fresh()
        {
            using var db = Db(1);
            var (service, live) = Build(db);
            var ravi = await db.Set<FieldPartner>().FirstAsync(p => p.Id == 1);
            Assert.Null((await service.Detail(1, Now, Now))!.Location);

            await live.Consent(ravi, Now);
            await live.Share(ravi, 12.9m, 77.6m, 5, Now);
            var seen = (await service.Detail(1, Now, Now.AddMinutes(1)))!;
            Assert.Equal(12.9m, seen.Location!.Latitude);
            Assert.Equal("Survey", seen.CurrentTask!.Title);
            Assert.Equal(2, seen.Tasks.Count);

            Assert.Null((await service.Detail(1, Now, Now.AddMinutes(30)))!.Location);
        }

        [Fact]
        public async Task An_unknown_partner_is_not_found()
        {
            using var db = Db(1);
            Assert.Null(await Build(db).Service.Detail(99, Now, Now));
        }

        [Theory]
        [InlineData("FieldPartner")]
        [InlineData("BrandPartner")]
        [InlineData("ApartmentPartner")]
        public async Task Only_Admin_opens_the_partner_endpoints(string role)
        {
            using var db = Db(1);
            var controller = new AdminPartnersController(Build(db).Service)
            {
                ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Role, role)], "t")) } }
            };
            Assert.Equal(403, (await controller.List(null, default)).Result is ObjectResult { StatusCode: var a } ? a : 0);
            Assert.Equal(403, (await controller.Detail(1, null, default)).Result is ObjectResult { StatusCode: var b } ? b : 0);
        }

        [Fact]
        public async Task Admin_home_has_the_trend_and_partner_activity()
        {
            using var db = Db(1);
            var home = new KonnetHomeService(new FieldPartnerRepository(db), new PartnerTaskRepository(db), new ApartmentsRepository(db),
                new ApartmentAvailabilityRepository(db), new BookingRepository(db), new BrandRepository(db), new EventRepository(db));
            var admin = await home.Admin(Now);
            Assert.NotNull(admin.FieldPartnerTrend);
            Assert.Contains(new[] { "up", "down", "flat" }, d => d == admin.FieldPartnerTrend!.Direction);
            Assert.NotNull(admin.PartnerActivity);   // only approved partners are listed
        }

        [Fact]
        public async Task Admin_home_lists_every_task_of_the_day_even_without_coordinates()
        {
            using var db = Db(1);
            var home = new KonnetHomeService(new FieldPartnerRepository(db), new PartnerTaskRepository(db), new ApartmentsRepository(db),
                new ApartmentAvailabilityRepository(db), new BookingRepository(db), new BrandRepository(db), new EventRepository(db));
            var admin = await home.Admin(Now);
            Assert.Equal(admin.TodayProgress.Total, admin.TodayTasks!.Count);
            Assert.Contains(admin.TodayTasks, t => t.Title == "Flyers" && t.FieldPartnerName == "Ravi");
            Assert.Empty(admin.LiveLocations);   // none of these tasks has coordinates, yet they are listed
        }
    }
}
