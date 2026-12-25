using System.Linq.Expressions;
using System.Reflection;
using System.Security.Claims;
using DoWhatta.API.Product.Apps.Konnet.Features.Apartmentss;
using DoWhatta.API.Product.Apps.Konnet.Features.Apartmentss.Command;
using DoWhatta.API.Product.Apps.Konnet.Features.Home;
using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;
using DoWhatta.API.Product.Security;
using DoWhatta.API.Product.Services;
using DoWhatta.Platform.DTO.Features.Apartmentss.Models;
using DoWhatta.Platform.Entities;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using AutoMapper;
using Xunit;

namespace DoWhatta.API.Product.Tests
{
    /// <summary>PUT and DELETE apartments/{id}: the owner or Admin only; an owner cannot change the contact number that decides ownership.</summary>
    public class ApartmentOwnerWriteTests
    {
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

        private sealed class Ctx : IProductContextResolver
        {
            public long ResolveOrganizationId(ClaimsPrincipal user) => 1;
            public string? ResolvePlatformUserId(ClaimsPrincipal user) => null;
            public long ResolveProductId(ClaimsPrincipal user) => 1;
        }

        private class HomeProxy : DispatchProxy
        {
            public int[] Mine = [];
            protected override object? Invoke(MethodInfo? m, object?[]? args) => m!.Name switch
            {
                "MyApartments" => Task.FromResult(Mine.Select(i => new Apartments { Id = i }).ToList()),
                "FindFieldPartner" => Task.FromResult<FieldPartner?>(null),
                _ => throw new NotSupportedException(m.Name)
            };
        }

        private sealed class Bus : IMediator
        {
            public object? Sent;
            public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken ct = default)
            {
                Sent = request;
                return Task.FromResult(default(TResponse)!);
            }
            public Task<object?> Send(object request, CancellationToken ct = default) => throw new NotSupportedException();
            public IAsyncEnumerable<TResponse> CreateStream<TResponse>(IStreamRequest<TResponse> r, CancellationToken ct = default) => throw new NotSupportedException();
            public IAsyncEnumerable<object?> CreateStream(object r, CancellationToken ct = default) => throw new NotSupportedException();
            public Task Publish(object n, CancellationToken ct = default) => Task.CompletedTask;
            public Task Publish<TNotification>(TNotification n, CancellationToken ct = default) where TNotification : INotification => Task.CompletedTask;
            public Task Send<TRequest>(TRequest r, CancellationToken ct = default) where TRequest : IRequest => Task.CompletedTask;
        }

        private static (global::ApartmentsController c, Bus bus) Make(string role, params int[] mine)
        {
            var rows = new List<Apartments> { new() { Id = 7, ApartmentName = "A", ContactNumber = "9990000001", SupportedEventTypes = "Weekend Event,Festival Event", AllowedPromotions = "Banners", AvailableAmenities = "Gym,Lift", Photos = "[]", TotalHouseholds = 120, Latitude = 12.5m, Longitude = 77.5m } };
            var home = DispatchProxy.Create<IKonnetHomeService, HomeProxy>();
            ((HomeProxy)(object)home).Mine = mine;
            var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Files:Root"] = Path.GetTempPath() }).Build();
            var photos = new ApartmentPhotos(new FileStore(config, null!, new Ctx()), new Repo(rows), home);
            var bus = new Bus();
            var c = new global::ApartmentsController(bus, home, new Repo(rows), new MapperConfiguration(cfg => cfg.CreateMap<Apartments, ApartmentsResponse>(), Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance).CreateMapper(), photos);
            c.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Role, role), new Claim(ClaimTypes.MobilePhone, "9990000002")], "test")) }
            };
            return (c, bus);
        }

        [Fact]
        public async Task Another_users_apartment_cannot_be_changed_or_deleted()
        {
            var (c, bus) = Make("ApartmentPartner", 8);
            Assert.Equal(403, Assert.IsType<ObjectResult>((await c.Update(7, new AddApartmentsRequest { ApartmentName = "x" }, default)).Result).StatusCode);
            Assert.Equal(403, Assert.IsType<ObjectResult>((await c.Delete(7, default)).Result).StatusCode);
            Assert.Null(bus.Sent);
        }

        [Fact]
        public async Task The_owner_changes_it_but_not_the_contact_number()
        {
            var (c, bus) = Make("ApartmentPartner", 7);
            await c.Update(7, new AddApartmentsRequest { ApartmentName = "B", ContactNumber = "9990000099" }, default);
            var sent = ((UpdateApartmentsCommand)bus.Sent!).Request;
            Assert.Equal("B", sent.ApartmentName);
            Assert.Equal("9990000001", sent.ContactNumber);
        }

        [Fact]
        public async Task The_owner_may_delete_and_Admin_may_do_both()
        {
            var (owner, bus1) = Make("FieldPartner", 7);
            await owner.Delete(7, default);
            Assert.IsType<DeleteApartmentsCommand>(bus1.Sent);

            var (admin, bus2) = Make("Admin");
            await admin.Update(7, new AddApartmentsRequest { ContactNumber = "9990000077" }, default);
            Assert.Equal("9990000077", ((UpdateApartmentsCommand)bus2.Sent!).Request.ContactNumber);
            await admin.Delete(7, default);
            Assert.IsType<DeleteApartmentsCommand>(bus2.Sent);
        }

        [Fact]
        public async Task A_missing_apartment_is_404()
        {
            var (c, _) = Make("Admin");
            Assert.IsType<NotFoundResult>((await c.Update(99, new AddApartmentsRequest(), default)).Result);
            Assert.IsType<NotFoundResult>((await c.Delete(99, default)).Result);
        }

        [Fact]
        public async Task The_owner_opens_it_with_ticked_lists_as_saved()
        {
            var (c, _) = Make("ApartmentPartner", 7);
            var ok = Assert.IsType<ApartmentsResponse>((await c.GetById(7, default)).Value);
            Assert.Equal("Weekend Event,Festival Event", ok.SupportedEventTypes);
            Assert.Equal("Banners", ok.AllowedPromotions);
            Assert.Equal("Gym,Lift", ok.AvailableAmenities);
            Assert.Equal(120, ok.TotalHouseholds);
            Assert.Equal(12.5m, ok.Latitude);
        }

        [Fact]
        public async Task Another_users_apartment_cannot_be_opened_but_Admin_may()
        {
            var (other, _) = Make("FieldPartner", 8);
            Assert.Equal(403, Assert.IsType<ObjectResult>((await other.GetById(7, default)).Result).StatusCode);
            var (admin, _) = Make("Admin");
            Assert.Equal("A", (await admin.GetById(7, default)).Value!.ApartmentName);
        }

        [Fact]
        public async Task Opening_a_missing_apartment_is_404()
        {
            var (c, _) = Make("Admin");
            Assert.IsType<NotFoundResult>((await c.GetById(99, default)).Result);
        }

        [Fact]
        public async Task A_save_without_a_contact_number_keeps_the_stored_one()
        {
            foreach (var role in new[] { "Admin", "ApartmentPartner" })
            {
                var (c, bus) = Make(role, 7);
                await c.Update(7, new AddApartmentsRequest { ApartmentName = "B" }, default);
                Assert.Equal("9990000001", ((UpdateApartmentsCommand)bus.Sent!).Request.ContactNumber);
            }
        }
    }
}
