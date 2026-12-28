using System.Linq.Expressions;
using System.Reflection;
using System.Security.Claims;
using System.Text.Json;
using DoWhatta.API.Product.Apps.Konnet.Features.Apartmentss;
using DoWhatta.API.Product.Apps.Konnet.Features.Home;
using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;
using DoWhatta.API.Product.Security;
using DoWhatta.API.Product.Services;
using DoWhatta.Platform.DTO.Features.Apartmentss.Models;
using DoWhatta.Platform.Entities;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace DoWhatta.API.Product.Tests
{
    public class ApartmentPhotoTests : IDisposable
    {
        private const string Photo = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
        private const string Licence = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";
        private readonly string _root = Path.Combine(Path.GetTempPath(), "photos-" + Guid.NewGuid().ToString("N"));

        public void Dispose() { if (Directory.Exists(_root)) Directory.Delete(_root, true); }

        private sealed class Ctx : IProductContextResolver
        {
            public long ResolveOrganizationId(ClaimsPrincipal user) => 1;
            public string? ResolvePlatformUserId(ClaimsPrincipal user) => user.FindFirstValue("uid");
            public long ResolveProductId(ClaimsPrincipal user) => 1;
        }

        private sealed class Repo(List<Apartments> rows) : IApartmentsRepository
        {
            public Task<Apartments> FindByIdAsync(long id, CancellationToken c = default) => Task.FromResult(rows.First(r => r.Id == id));
            public Task<IEnumerable<Apartments>> FindAllAsync(Expression<Func<Apartments, bool>> e, CancellationToken c = default) => Task.FromResult(rows.Where(e.Compile()));
            public Task<IEnumerable<Apartments>> FindAllAsync(CancellationToken c = default) => Task.FromResult<IEnumerable<Apartments>>(rows);
            public Task<Apartments> FindorAddSync(Expression<Func<Apartments, bool>> e, Apartments p, CancellationToken c = default) => throw new NotSupportedException();
            public Task<Apartments> AddAsync(Apartments p, CancellationToken c = default) => throw new NotSupportedException();
            public Task<Apartments> UpdateAsync(Apartments p, CancellationToken c = default) => Task.FromResult(p);
            public Task DeleteAsync(Apartments p, CancellationToken c = default) => Task.CompletedTask;
        }

        /// <summary>Only ListedApartments and FindFieldPartner are used by the photo rule.</summary>
        private class HomeProxy : DispatchProxy
        {
            public List<Apartments> Listed = new();
            protected override object? Invoke(MethodInfo? m, object?[]? args) => m!.Name switch
            {
                "ListedApartments" => Task.FromResult(Listed),
                "FindFieldPartner" => Task.FromResult<FieldPartner?>(null),
                _ => throw new NotSupportedException(m.Name)
            };
        }

        private (ApartmentPhotos Rule, FileStore Store) Build(List<Apartments> rows, List<Apartments> listed)
        {
            var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Files:Root"] = _root }).Build();
            var store = new FileStore(config, null!, new Ctx());
            Directory.CreateDirectory(store.FolderFor(1));
            Write(store, Photo, "image/jpeg", "Apartments", "Photos", "7");
            Write(store, Licence, "image/jpeg", "FieldPartner", "DrivingLicense", "7");
            var home = DispatchProxy.Create<IKonnetHomeService, HomeProxy>();
            ((HomeProxy)(object)home).Listed = listed;
            return (new ApartmentPhotos(store, new Repo(rows), home), store);
        }

        private static void Write(FileStore s, string id, string type, string entity, string field, string owner)
        {
            File.WriteAllBytes(s.DataPath(1, id), [0xFF, 0xD8, 0xFF]);
            File.WriteAllText(s.MetaPath(1, id), JsonSerializer.Serialize(new StoredFile(id, id + ".jpg", type, 3, owner, null, entity, field, DateTime.UtcNow)));
        }

        private static ClaimsPrincipal User(string uid, string mobile, params string[] roles) =>
            new(new ClaimsIdentity([new Claim("uid", uid), new Claim(ClaimTypes.MobilePhone, mobile), .. roles.Select(r => new Claim(ClaimTypes.Role, r))], "test"));

        [Fact]
        public void Request_and_entity_carry_state_households_and_photos()
        {
            var request = JsonSerializer.Deserialize<AddApartmentsRequest>("{\"apartmentName\":\"A\",\"address\":\"B\",\"state\":\"Karnataka\",\"totalHouseholds\":\"250\",\"photos\":\"x,y\"}", new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
            Assert.Equal("Karnataka", request.State);
            Assert.Equal(250, request.TotalHouseholds);
            Assert.Equal("x,y", request.Photos);
            var blank = JsonSerializer.Deserialize<AddApartmentsRequest>("{\"totalHouseholds\":\"\"}", new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
            Assert.Null(blank.TotalHouseholds);
        }

        [Fact]
        public async Task Own_apartment_photo_is_accepted_but_other_uploads_and_other_peoples_files_are_not()
        {
            var (rule, store) = Build([], []);
            var me = User("7", "9990000011");
            Assert.Null(await rule.Validate(me, Photo, null, default));
            Assert.NotNull(await rule.Validate(me, Licence, null, default));                       // not tagged as an apartment photo
            Assert.NotNull(await rule.Validate(User("8", "9990000022"), Photo, null, default));    // somebody else's upload
            Assert.NotNull(await rule.Validate(me, "not-an-id", null, default));
            Assert.NotNull(await rule.Validate(me, string.Join(',', Enumerable.Range(0, 11).Select(i => i.ToString("x32"))), null, default));
            Assert.Null(await rule.Validate(User("8", "9990000022"), Photo, Photo, default));      // already on the apartment
        }

        [Fact]
        public async Task Photo_opens_for_listed_or_own_apartments_only()
        {
            var apt = new Apartments { Id = 1, Photos = Photo, ContactNumber = "9990000033", FieldPartnerID = 5 };
            var (hidden, store) = Build([apt], []);
            var file = (await store.Find(1, Photo, default))!;
            var brand = User("9", "9990000044", "BrandPartner");
            Assert.False(await hidden.CanView(brand, file, default));                               // not listed
            Assert.True(await hidden.CanView(User("10", "9990000033"), file, default));            // the apartment's own contact

            var (listed, _) = Build([apt], [apt]);
            Assert.True(await listed.CanView(brand, file, default));                                // listed

            var licence = (await store.Find(1, Licence, default))!;
            var lic = new Apartments { Id = 2, Photos = Licence };
            var (sneaky, _) = Build([lic], [lic]);
            Assert.False(await sneaky.CanView(brand, licence, default));                            // not an apartment photo
        }
    }
}
