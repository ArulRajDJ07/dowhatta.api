using System.Security.Claims;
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
    /// <summary>Live location is personal data: consent first, only on a task, latest position only, Admin of the same organization only.</summary>
    public class LiveLocationTests : IDisposable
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

        public LiveLocationTests()
        {
            _conn.Open();
            using var db = Db(1);
            db.Database.EnsureCreated();
            db.Add(Partner("Ravi", "9990000011"));
            db.Add(Partner("Asha", "9990000012"));
            db.SaveChanges();
        }

        private static FieldPartner Partner(string name, string mobile) => new()
        {
            FullName = name, MobileNumber = mobile, DateOfBirth = new DateTime(1990, 1, 1), Gender = "M", CurrentAddress = "a", City = "c", Pincode = "1",
            VehicleType = "Bike", VehicleNumber = "v", DriversLicenseNumber = "d", ProfilePhoto = "p", AadharFront = "a", AadharBack = "a", DrivingLicense = "d",
            AccountHolderName = "h", BankName = "b", AccountNumber = "1", IFSCCode = "i", EmergencyContactNumber = "9"
        };

        public void Dispose() => _conn.Dispose();

        private DoWhattaProductDBContext Db(long? org) =>
            new(new DbContextOptionsBuilder<DoWhattaProductDBContext>().UseSqlite(_conn).Options, new Caller(org));

        private LiveLocationService Service(DoWhattaProductDBContext db) =>
            new(new FieldPartnerLocationRepository(db), new PartnerTaskRepository(db), new FieldPartnerRepository(db));

        private static async Task Task_(DoWhattaProductDBContext db, int partner, string status, DateTime? day = null)
        {
            db.Add(new PartnerTask { FieldPartnerId = partner, Title = "Flyers", TaskType = "Visit", ScheduledDate = day ?? Now.Date, Status = status });
            await db.SaveChangesAsync();
        }

        [Fact]
        public async Task Nothing_is_stored_without_consent()
        {
            using var db = Db(1);
            await Task_(db, 1, "In Progress");
            var ravi = await db.Set<FieldPartner>().FirstAsync(p => p.Id == 1);
            Assert.Equal(ShareResult.NoConsent, await Service(db).Share(ravi, 12.9m, 77.6m, 5, Now));
            Assert.Empty(await db.Set<FieldPartnerLocation>().ToListAsync());
        }

        [Theory]
        [InlineData("Pending")]
        [InlineData("Completed")]
        public async Task A_position_is_taken_only_while_a_task_is_under_way(string status)
        {
            using var db = Db(1);
            await Task_(db, 1, status);
            var ravi = await db.Set<FieldPartner>().FirstAsync(p => p.Id == 1);
            var live = Service(db);
            await live.Consent(ravi, Now);
            Assert.Equal(ShareResult.NotOnATask, await live.Share(ravi, 12.9m, 77.6m, 5, Now));
            Assert.Null((await db.Set<FieldPartnerLocation>().SingleAsync()).Latitude);
        }

        [Fact]
        public async Task Only_the_latest_position_is_kept_and_bad_positions_are_refused()
        {
            using var db = Db(1);
            await Task_(db, 1, "In Progress");
            var ravi = await db.Set<FieldPartner>().FirstAsync(p => p.Id == 1);
            var live = Service(db);
            await live.Consent(ravi, Now);
            Assert.Equal(ShareResult.Saved, await live.Share(ravi, 12.9m, 77.6m, 5, Now));
            Assert.Equal(ShareResult.Saved, await live.Share(ravi, 12.95m, 77.65m, 8, Now.AddMinutes(1)));
            Assert.Equal(ShareResult.BadPosition, await live.Share(ravi, 95m, 77m, null, Now));
            Assert.Equal(ShareResult.BadPosition, await live.Share(ravi, 0m, 0m, null, Now));
            var row = await db.Set<FieldPartnerLocation>().SingleAsync();   // one row, no history
            Assert.Equal((12.95m, 77.65m), (row.Latitude, row.Longitude));
        }

        [Fact]
        public async Task Admin_sees_fresh_positions_of_partners_on_a_task_and_stale_ones_are_deleted()
        {
            using var db = Db(1);
            await Task_(db, 1, "Check-in");
            await Task_(db, 2, "In Progress");
            var live = Service(db);
            foreach (var id in new[] { 1, 2 })
            {
                var p = await db.Set<FieldPartner>().FirstAsync(x => x.Id == id);
                await live.Consent(p, Now);
                await live.Share(p, 12.9m, 77.6m, null, id == 1 ? Now : Now.AddMinutes(-30));
            }
            var seen = await live.ForAdmin(Now.AddMinutes(1));
            Assert.Equal(new[] { "Ravi" }, seen.Select(s => s.FieldPartnerName));
            Assert.Null((await db.Set<FieldPartnerLocation>().SingleAsync(l => l.FieldPartnerId == 2)).Latitude);  // stale: forgotten
        }

        [Fact]
        public async Task Finishing_the_task_forgets_the_position_and_withdrawing_deletes_the_row()
        {
            using var db = Db(1);
            await Task_(db, 1, "In Progress");
            var ravi = await db.Set<FieldPartner>().FirstAsync(p => p.Id == 1);
            var live = Service(db);
            await live.Consent(ravi, Now);
            await live.Share(ravi, 12.9m, 77.6m, null, Now);

            (await db.Set<PartnerTask>().SingleAsync()).Status = "Completed";
            await db.SaveChangesAsync();
            await live.ForgetIfIdle(1, Now);
            var row = await db.Set<FieldPartnerLocation>().SingleAsync();
            Assert.Null(row.Latitude);
            Assert.True((await live.Status(ravi, Now)).Sharing);   // consent stands

            await live.Withdraw(ravi);
            Assert.Empty(await db.Set<FieldPartnerLocation>().ToListAsync());
        }

        [Fact]
        public async Task Another_organization_sees_nothing()
        {
            using (var org1 = Db(1))
            {
                await Task_(org1, 1, "In Progress");
                var ravi = await org1.Set<FieldPartner>().FirstAsync(p => p.Id == 1);
                var live = Service(org1);
                await live.Consent(ravi, Now);
                await live.Share(ravi, 12.9m, 77.6m, null, Now);
                Assert.Single(await live.ForAdmin(Now));
            }
            using var org2 = Db(2);
            Assert.Empty(await Service(org2).ForAdmin(Now));
        }

        [Theory]
        [InlineData("FieldPartner")]
        [InlineData("BrandPartner")]
        [InlineData("")]
        public async Task Only_admin_can_read_positions(string role)
        {
            var controller = new LiveLocationController(null!, null!)
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = new DefaultHttpContext
                    {
                        User = new ClaimsPrincipal(new ClaimsIdentity(role == "" ? [] : [new Claim(ClaimTypes.Role, role)], "test"))
                    }
                }
            };
            var result = await controller.GetAll(default);
            Assert.Equal(403, Assert.IsType<ObjectResult>(result.Result).StatusCode);
        }

        [Theory]
        [InlineData("{\"granted\":true}", true)]
        [InlineData("{\"granted\":\"true\"}", true)]
        [InlineData("{\"granted\":\"Yes\"}", true)]
        [InlineData("{\"granted\":false}", false)]
        [InlineData("{\"granted\":\"\"}", false)]
        [InlineData("{}", false)]
        public void Consent_accepts_what_a_form_posts(string json, bool expected)
            => Assert.Equal(expected, System.Text.Json.JsonSerializer.Deserialize<ConsentRequest>(json, new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web))!.Granted);
    }
}
