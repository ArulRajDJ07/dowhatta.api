using System.Linq.Expressions;
using System.Security.Claims;
using System.Text.Json;
using AutoMapper;
using DoWhatta.API.Product.Apps.Konnet.Features.FieldPartners;
using DoWhatta.API.Product.Apps.Konnet.Features.FieldPartners.Mapper;
using DoWhatta.API.Product.Controllers;
using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;
using DoWhatta.API.Product.Security;
using DoWhatta.API.Product.Services;
using DoWhatta.Platform.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace DoWhatta.API.Product.Tests
{
    /// <summary>An Admin adds a field partner; the partner signs in later with their own number; profile pictures.</summary>
    public class AdminPartnerTests : IDisposable
    {
        private const string Photo = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
        private const string Licence = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";
        private const string Pdf = "cccccccccccccccccccccccccccccccc";
        private readonly string _root = Path.Combine(Path.GetTempPath(), "partner-photos-" + Guid.NewGuid().ToString("N"));

        public void Dispose() { if (Directory.Exists(_root)) Directory.Delete(_root, true); }

        private sealed class Ctx : IProductContextResolver
        {
            public long ResolveOrganizationId(ClaimsPrincipal user) => 1;
            public string? ResolvePlatformUserId(ClaimsPrincipal user) => user.FindFirstValue("uid");
            public long ResolveProductId(ClaimsPrincipal user) => 1;
        }

        private sealed class Repo(List<FieldPartner> rows) : IFieldPartnerRepository
        {
            public Task<FieldPartner> FindByIdAsync(long id, CancellationToken c = default) => Task.FromResult(rows.First(r => r.Id == id));
            public Task<IEnumerable<FieldPartner>> FindAllAsync(Expression<Func<FieldPartner, bool>> e, CancellationToken c = default) => Task.FromResult(rows.Where(e.Compile()));
            public Task<IEnumerable<FieldPartner>> FindAllAsync(CancellationToken c = default) => Task.FromResult<IEnumerable<FieldPartner>>(rows);
            public Task<FieldPartner> FindorAddSync(Expression<Func<FieldPartner, bool>> e, FieldPartner p, CancellationToken c = default) => throw new NotSupportedException();
            public Task<FieldPartner> AddAsync(FieldPartner p, CancellationToken c = default) { p.Id = rows.Count + 1; rows.Add(p); return Task.FromResult(p); }
            public Task<FieldPartner> UpdateAsync(FieldPartner p, CancellationToken c = default) => Task.FromResult(p);
            public Task DeleteAsync(FieldPartner p, CancellationToken c = default) => Task.CompletedTask;
        }

        private static FieldPartnerProfileService Service(List<FieldPartner> rows) =>
            new(new Repo(rows), new MapperConfiguration(c => c.AddProfile<FieldPartnerMapper>(), NullLoggerFactory.Instance).CreateMapper());

        private (PartnerPhotos Rule, FileStore Store) Photos(List<FieldPartner> rows)
        {
            var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Files:Root"] = _root }).Build();
            var store = new FileStore(config, null!, new Ctx());
            Directory.CreateDirectory(store.FolderFor(1));
            Write(store, Photo, "image/jpeg", "9");   // uploaded by the Admin (uid 9)
            Write(store, Licence, "image/jpeg", "7");
            Write(store, Pdf, "application/pdf", "9");
            return (new PartnerPhotos(store, new Repo(rows)), store);
        }

        private static void Write(FileStore s, string id, string type, string owner)
        {
            File.WriteAllBytes(s.DataPath(1, id), [0xFF, 0xD8, 0xFF]);
            File.WriteAllText(s.MetaPath(1, id), JsonSerializer.Serialize(new StoredFile(id, id + ".jpg", type, 3, owner, null, null, null, DateTime.UtcNow)));
        }

        private static ClaimsPrincipal User(string uid, string mobile, params string[] roles) =>
            new(new ClaimsIdentity([new Claim("uid", uid), new Claim(ClaimTypes.MobilePhone, mobile), .. roles.Select(r => new Claim(ClaimTypes.Role, r))], "test"));

        private static T As<T>(T controller, ClaimsPrincipal user) where T : ControllerBase
        {
            controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = user } };
            return controller;
        }

        private static AdminAddPartnerRequest Request(string mobile = "+91 98765 43210") =>
            new() { FullName = " Ravi Kumar ", MobileNumber = mobile, City = "Chennai", VehicleType = "Bike" };

        [Fact]
        public async Task Admin_adds_an_approved_partner_with_digits_only_and_sees_what_is_still_missing()
        {
            var rows = new List<FieldPartner>();
            var result = await Service(rows).AddByAdmin(Request());

            var saved = Assert.Single(rows);
            Assert.Equal("919876543210", saved.MobileNumber);
            Assert.Equal("Ravi Kumar", saved.FullName);
            Assert.Equal("Approved", saved.ApprovalStatus);
            Assert.False(result.IsComplete);
            Assert.Contains("AadharFront", result.MissingFields);      // the partner uploads their own documents later
            Assert.Contains("DrivingLicense", result.MissingFields);
            Assert.DoesNotContain("FullName", result.MissingFields);
            Assert.DoesNotContain("City", result.MissingFields);
        }

        [Theory]
        [InlineData(null, "9876543210", "Chennai", "Full name")]
        [InlineData("Ravi", "9876543210", " ", "City")]
        [InlineData("Ravi", "12345", "Chennai", "Mobile number")]
        [InlineData("Ravi", "+1234567890123456789", "Chennai", "Mobile number")]
        public async Task A_partner_needs_a_name_a_city_and_a_real_number(string? name, string mobile, string city, string complaint)
        {
            var rows = new List<FieldPartner>();
            var ex = await Assert.ThrowsAsync<System.ComponentModel.DataAnnotations.ValidationException>(() =>
                Service(rows).AddByAdmin(new AdminAddPartnerRequest { FullName = name, MobileNumber = mobile, City = city }));
            Assert.Contains(complaint, ex.Message);
            Assert.Empty(rows);
        }

        [Fact]
        public async Task The_same_number_cannot_be_added_twice_even_with_another_country_code_format()
        {
            var rows = new List<FieldPartner> { new() { Id = 1, MobileNumber = "9876543210", FullName = "Existing" } };
            var ex = await Assert.ThrowsAsync<System.ComponentModel.DataAnnotations.ValidationException>(() => Service(rows).AddByAdmin(Request("+91 98765-43210")));
            Assert.Contains("already exists", ex.Message);
            Assert.Single(rows);
        }

        [Fact]
        public async Task The_partner_signing_in_later_with_a_country_code_gets_the_record_the_admin_made()
        {
            var rows = new List<FieldPartner>();
            var service = Service(rows);
            await service.AddByAdmin(new AdminAddPartnerRequest { FullName = "Ravi", MobileNumber = "9876543210", City = "Pune" });

            var mine = await service.GetMine("919876543210");     // the number as OTP sign-in puts it in the token
            Assert.NotNull(mine);
            Assert.Equal("Approved", mine!.Partner.ApprovalStatus);
            Assert.Equal("Ravi", mine.Partner.FullName);

            await service.PatchMine("919876543210", JsonDocument.Parse("{\"BankName\":\"SBI\"}").RootElement);
            Assert.Single(rows);                                    // updated, not a second record
            Assert.Equal("SBI", rows[0].BankName);
            Assert.Equal("Approved", rows[0].ApprovalStatus);
        }

        [Fact]
        public async Task Add_and_list_are_admin_only()
        {
            var rows = new List<FieldPartner> { new() { Id = 1, FullName = "A", MobileNumber = "9990000001", ApprovalStatus = "Approved", AadharFront = "secret", AccountNumber = "123" } };
            var (rule, _) = Photos(rows);
            foreach (var role in new[] { "FieldPartner", "ApartmentPartner", "BrandPartner" })
            {
                var c = As(new FieldPartnerAdminController(Service(rows), rule), User("5", "9990000009", role));
                Assert.Equal(403, Assert.IsType<ObjectResult>((await c.Add(Request(), default)).Result).StatusCode);
                Assert.Equal(403, Assert.IsType<ObjectResult>((await c.List(default)).Result).StatusCode);
            }
            Assert.Single(rows);

            var admin = As(new FieldPartnerAdminController(Service(rows), rule), User("9", "9990000009", "Admin"));
            Assert.Equal("Approved", (await admin.Add(Request(), default)).Value!.Partner.ApprovalStatus);
            var list = (await admin.List(default)).Value!;
            Assert.Equal(new[] { "Ravi Kumar", "A" }, list.Select(p => p.FullName));   // newest first
            Assert.DoesNotContain("AadharFront", JsonSerializer.Serialize(list));  // documents and bank details never in the list
            Assert.DoesNotContain("AccountNumber", JsonSerializer.Serialize(list));
        }

        [Fact]
        public async Task Duplicate_and_bad_input_come_back_as_400_not_500()
        {
            var rows = new List<FieldPartner>();
            var (rule, _) = Photos(rows);
            var admin = As(new FieldPartnerAdminController(Service(rows), rule), User("9", "9990000009", "Admin"));
            await admin.Add(Request(), default);
            var again = await admin.Add(Request(), default);
            Assert.Equal(400, Assert.IsAssignableFrom<ObjectResult>(again.Result).StatusCode);
        }

        [Fact]
        public async Task The_admin_may_attach_only_a_picture_they_uploaded()
        {
            var (rule, _) = Photos([]);
            var admin = User("9", "9990000009", "Admin");
            Assert.Null(await rule.Validate(admin, Photo, default));
            Assert.Null(await rule.Validate(admin, null, default));
            Assert.NotNull(await rule.Validate(admin, Licence, default));          // somebody else's upload
            Assert.NotNull(await rule.Validate(admin, Pdf, default));              // not a picture
            Assert.NotNull(await rule.Validate(admin, "nope", default));

            var rows = new List<FieldPartner>();
            var (r2, _) = Photos(rows);
            var controller = As(new FieldPartnerAdminController(Service(rows), r2), admin);
            var bad = await controller.Add(new AdminAddPartnerRequest { FullName = "R", MobileNumber = "9876543210", City = "C", ProfilePhoto = Licence }, default);
            Assert.Equal(400, Assert.IsAssignableFrom<ObjectResult>(bad.Result).StatusCode);
            Assert.Empty(rows);
        }

        [Fact]
        public async Task A_partner_opens_their_own_picture_and_nothing_else()
        {
            var rows = new List<FieldPartner> { new() { Id = 1, MobileNumber = "9876543210", ProfilePhoto = Photo, DrivingLicense = Licence } };
            var (rule, store) = Photos(rows);
            var photo = (await store.Find(1, Photo, default))!;
            var licence = (await store.Find(1, Licence, default))!;
            var pdf = (await store.Find(1, Pdf, default))!;

            Assert.True(await rule.CanView(User("20", "919876543210", "FieldPartner"), photo, default));   // their own picture, number with country code
            Assert.False(await rule.CanView(User("21", "9990000055", "FieldPartner"), photo, default));    // another partner
            Assert.False(await rule.CanView(User("20", "919876543210", "FieldPartner"), licence, default)); // their licence is not a profile picture
            Assert.False(await rule.CanView(User("20", "919876543210", "FieldPartner"), pdf, default));
            Assert.False(await rule.CanView(new ClaimsPrincipal(new ClaimsIdentity([new Claim("uid", "1")], "test")), photo, default)); // no mobile in the token
        }
    }
}
