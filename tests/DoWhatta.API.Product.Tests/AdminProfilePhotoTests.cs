using System.Security.Claims;
using DoWhatta.API.Product.Apps.Konnet.Features.FieldPartners;
using DoWhatta.API.Product.Apps.Konnet.Features.Home;
using DoWhatta.API.Product.Controllers;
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
    /// <summary>The Admin's header photo: kept by mobile number, Admin only, own organization only, cleared with an empty id.</summary>
    public class AdminProfilePhotoTests : IDisposable
    {
        private sealed class Caller(long? org) : IUserContextProvider
        {
            public Dictionary<string, StringValues> Headers => new();
            public UserIdentity GetUserIdentity() => new(1, "u@example.com");
            public long? OrganizationId => org;
            public string? CorrelationId => null;
        }

        private readonly SqliteConnection _conn = new("DataSource=:memory:");

        public AdminProfilePhotoTests()
        {
            _conn.Open();
            using var db = Db(1);
            db.Database.EnsureCreated();
        }

        public void Dispose() => _conn.Dispose();

        private DoWhattaProductDBContext Db(long? org) =>
            new(new DbContextOptionsBuilder<DoWhattaProductDBContext>().UseSqlite(_conn).Options, new Caller(org));

        private static ProfileController Controller(DoWhattaProductDBContext db, string role, string mobile = "+91 98765 43210")
        {
            var partners = new FieldPartnerRepository(db);
            var home = new KonnetHomeService(partners, new PartnerTaskRepository(db), new ApartmentsRepository(db), new ApartmentAvailabilityRepository(db),
                new BookingRepository(db), new BrandRepository(db), new EventRepository(db));
            return new ProfileController(home, new AdminProfileRepository(db), new PartnerPhotos(null!, partners))
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = new DefaultHttpContext
                    {
                        User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Role, role), new Claim(ClaimTypes.MobilePhone, mobile)], "t"))
                    }
                }
            };
        }

        [Fact]
        public async Task An_Admin_with_a_saved_photo_gets_it_in_the_header()
        {
            using var db = Db(1);
            db.Add(new AdminProfile { MobileKey = "9876543210", ProfilePhoto = "abc123" });
            await db.SaveChangesAsync();
            Assert.Equal("abc123", (await Controller(db, "Admin").Me(default)).PhotoFileId);
            Assert.Equal("abc123", (await Controller(db, "Admin", "9876543210").Me(default)).PhotoFileId);   // same number, written differently
            Assert.Null((await Controller(db, "Admin", "9000000000").Me(default)).PhotoFileId);              // another Admin
            Assert.Null((await Controller(db, "BrandPartner").Me(default)).PhotoFileId);                    // only Admins read it
        }

        [Theory]
        [InlineData("Admin")]
        [InlineData("ApartmentPartner")]
        [InlineData("BrandPartner")]
        public async Task A_role_without_a_partner_record_saves_and_clears_its_name(string role)
        {
            using var db = Db(1);
            var saved = (await Controller(db, role).SetName(new ProfileController.NameRequest { DisplayName = "  Asha Rao " }, default)).Value!;
            Assert.Equal("Asha Rao", saved.DisplayName);
            Assert.Equal("Asha Rao", (await Controller(db, role, "9876543210").Me(default)).DisplayName);   // same number, written differently
            Assert.Null((await Controller(db, role, "9000000000").Me(default)).DisplayName);                // someone else

            Assert.Null((await Controller(db, role).SetName(new ProfileController.NameRequest { DisplayName = " " }, default)).Value!.DisplayName);
        }

        [Theory]
        [InlineData("ApartmentPartner")]
        [InlineData("BrandPartner")]
        public async Task One_save_sets_the_name_and_refuses_a_photo_from_a_partner(string role)
        {
            using var db = Db(1);
            Assert.Equal("Asha Rao", (await Controller(db, role).Save(new ProfileController.ProfileRequest { DisplayName = "Asha Rao" }, default)).Value!.DisplayName);
            var refused = await Controller(db, role).Save(new ProfileController.ProfileRequest { DisplayName = "Asha Rao", PhotoFileId = "abc" }, default);
            Assert.Equal(403, ((ObjectResult)refused.Result!).StatusCode);
        }

        [Fact]
        public async Task A_name_longer_than_100_characters_is_refused()
        {
            using var db = Db(1);
            var result = await Controller(db, "Admin").SetName(new ProfileController.NameRequest { DisplayName = new string('a', 101) }, default);
            Assert.IsAssignableFrom<ObjectResult>(result.Result);
            Assert.Equal(400, ((ObjectResult)result.Result!).StatusCode);
        }

        [Fact]
        public async Task Another_organization_does_not_see_the_photo()
        {
            using (var db = Db(1)) { db.Add(new AdminProfile { MobileKey = "9876543210", ProfilePhoto = "abc123" }); await db.SaveChangesAsync(); }
            using var other = Db(2);
            Assert.Null((await Controller(other, "Admin").Me(default)).PhotoFileId);
        }

        [Fact]
        public async Task An_empty_id_clears_the_photo_and_keeps_one_row()
        {
            using var db = Db(1);
            db.Add(new AdminProfile { MobileKey = "9876543210", ProfilePhoto = "abc123" });
            await db.SaveChangesAsync();
            var result = await Controller(db, "Admin").SetPhoto(new ProfileController.PhotoRequest { PhotoFileId = " " }, default);
            Assert.Null(result.Value!.PhotoFileId);
            Assert.Single(await db.Set<AdminProfile>().ToListAsync());
        }

        [Fact]
        public async Task The_first_save_creates_the_row()
        {
            using var db = Db(1);
            await Controller(db, "Admin").SetPhoto(new ProfileController.PhotoRequest(), default);
            Assert.Equal("9876543210", (await db.Set<AdminProfile>().SingleAsync()).MobileKey);
        }

        [Theory]
        [InlineData("FieldPartner")]
        [InlineData("BrandPartner")]
        [InlineData("ApartmentPartner")]
        public async Task Only_Admin_sets_the_photo(string role)
        {
            using var db = Db(1);
            var result = await Controller(db, role).SetPhoto(new ProfileController.PhotoRequest(), default);
            Assert.Equal(403, (result.Result as ObjectResult)?.StatusCode);
            Assert.Empty(await db.Set<AdminProfile>().ToListAsync());
        }

        [Fact]
        public async Task A_photo_the_caller_did_not_upload_is_refused()
        {
            using var db = Db(1);
            var c = Controller(db, "Admin");
            var result = await c.SetPhoto(new ProfileController.PhotoRequest { PhotoFileId = "not-a-file-id" }, default);
            Assert.Equal(400, (result.Result as ObjectResult)?.StatusCode);
            Assert.Empty(await db.Set<AdminProfile>().ToListAsync());
        }
    }
}
