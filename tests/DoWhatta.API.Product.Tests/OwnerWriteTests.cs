using System.Linq.Expressions;
using System.Security.Claims;
using AutoMapper;
using DoWhatta.API.Product.Apps.Konnet.Features.ApartmentAvailabilities;
using DoWhatta.API.Product.Apps.Konnet.Features.Brands;
using DoWhatta.API.Product.Apps.Konnet.Features.Home;
using DoWhatta.API.Product.Controllers.Konnet;
using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;
using DoWhatta.Platform.Data.Base;
using DoWhatta.Platform.DTO.Features.ApartmentAvailabilities.Models;
using DoWhatta.Platform.DTO.Features.Brands.Models;
using DoWhatta.Platform.Entities;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace DoWhatta.API.Product.Tests
{
    /// <summary>PUT brand/{id} and PUT apartmentavailability/{id}: the owner or Admin only, and an owner cannot change ownership or approval fields.</summary>
    public class OwnerWriteTests
    {
        private class Fake<T>(List<T> rows) : IBaseRepository<T> where T : BaseEntity
        {
            public Task<T> FindByIdAsync(long id, CancellationToken c = default) => Task.FromResult(rows.First(r => r.Id == id));
            public Task<IEnumerable<T>> FindAllAsync(Expression<Func<T, bool>> e, CancellationToken c = default) => Task.FromResult(rows.Where(e.Compile()));
            public Task<IEnumerable<T>> FindAllAsync(CancellationToken c = default) => Task.FromResult<IEnumerable<T>>(rows);
            public Task<T> FindorAddSync(Expression<Func<T, bool>> e, T p, CancellationToken c = default) => throw new NotSupportedException();
            public Task<T> AddAsync(T p, CancellationToken c = default) => throw new NotSupportedException();
            public Task<T> UpdateAsync(T p, CancellationToken c = default) => Task.FromResult(p);
            public Task DeleteAsync(T p, CancellationToken c = default) => Task.CompletedTask;
        }
        private sealed class BrandRepo(List<Brand> r) : Fake<Brand>(r), IBrandRepository;
        private sealed class AvailRepo(List<ApartmentAvailability> r) : Fake<ApartmentAvailability>(r), IApartmentAvailabilityRepository;

        /// <summary>Records what the controller sends and answers with an empty response.</summary>
        private sealed class Bus : IMediator
        {
            public object? Sent;
            public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken ct = default)
            {
                Sent = request;
                return Task.FromResult((TResponse)Activator.CreateInstance(typeof(TResponse))!);
            }
            public Task<object?> Send(object request, CancellationToken ct = default) => throw new NotSupportedException();
            public IAsyncEnumerable<TResponse> CreateStream<TResponse>(IStreamRequest<TResponse> r, CancellationToken ct = default) => throw new NotSupportedException();
            public IAsyncEnumerable<object?> CreateStream(object r, CancellationToken ct = default) => throw new NotSupportedException();
            public Task Publish(object n, CancellationToken ct = default) => Task.CompletedTask;
            public Task Publish<TNotification>(TNotification n, CancellationToken ct = default) where TNotification : INotification => Task.CompletedTask;
            public Task Send<TRequest>(TRequest r, CancellationToken ct = default) where TRequest : IRequest => Task.CompletedTask;
        }

        private sealed class Home(params int[] mine) : IKonnetHomeService
        {
            public Task<List<Apartments>> MyApartments(KonnetCaller c, CancellationToken ct = default) =>
                Task.FromResult(mine.Select(i => new Apartments { Id = i }).ToList());
            public Task<List<Apartments>> ListedApartments(CancellationToken ct = default) => throw new NotSupportedException();
            public Task<FieldPartnerHome> FieldPartner(KonnetCaller c, DateTime d, CancellationToken ct = default) => throw new NotSupportedException();
            public Task<ApartmentPartnerHome> ApartmentPartner(KonnetCaller c, DateTime d, CancellationToken ct = default) => throw new NotSupportedException();
            public Task<AdminHome> Admin(DateTime d, CancellationToken ct = default) => throw new NotSupportedException();
            public Task<BrandPartnerHome> BrandPartner(KonnetCaller c, DateTime d, CancellationToken ct = default) => throw new NotSupportedException();
            public Task<FieldPartner?> FindFieldPartner(KonnetCaller c, CancellationToken ct = default) => throw new NotSupportedException();
            public Task<List<HomeTask>> MyTasks(KonnetCaller c, CancellationToken ct = default) => throw new NotSupportedException();
            public Task<List<HomeTask>> MyTasksFor(int id, CancellationToken ct = default) => throw new NotSupportedException();
            public Task<List<HomeBooking>> MyBookings(KonnetCaller c, CancellationToken ct = default) => throw new NotSupportedException();
        }

        private static T WithUser<T>(T controller, string role, string? mobile) where T : ControllerBase
        {
            var claims = new List<Claim> { new(ClaimTypes.Role, role) };
            if (mobile is not null) claims.Add(new(ClaimTypes.MobilePhone, mobile));
            controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, "test")) } };
            return controller;
        }

        private static (BrandController c, Bus bus) Brands(string role, string? mobile)
        {
            var rows = new List<Brand> { new() { Id = 1, BrandName = "Harman", Phone = "9990000001", Status = "Pending" } };
            var mapper = new MapperConfiguration(c => c.AddProfile<BrandMapper>(), NullLoggerFactory.Instance).CreateMapper();
            var bus = new Bus();
            return (WithUser(new BrandController(bus, new BrandRepo(rows), mapper), role, mobile), bus);
        }

        [Fact]
        public async Task Another_users_brand_cannot_be_changed()
        {
            var (c, bus) = Brands("BrandPartner", "9990000002");
            var r = await c.Update(1, new AddBrandRequest { BrandName = "x" }, default);
            Assert.Equal(403, Assert.IsType<ObjectResult>(r.Result).StatusCode);
            Assert.Null(bus.Sent);
        }

        [Fact]
        public async Task A_brand_changes_itself_but_not_its_phone_or_status()
        {
            var (c, bus) = Brands("BrandPartner", "9990000001");
            await c.Update(1, new AddBrandRequest { BrandName = "Harman 2", Phone = "9990000009", Status = "Approved" }, default);
            var sent = ((UpdateBrandCommand)bus.Sent!).Request;
            Assert.Equal("Harman 2", sent.BrandName);
            Assert.Equal("9990000001", sent.Phone);
            Assert.Equal("Pending", sent.Status);
        }

        [Fact]
        public async Task Admin_may_change_any_brand_but_status_still_only_by_approve()
        {
            var (c, bus) = Brands("Admin", null);
            await c.Update(1, new AddBrandRequest { BrandName = "Harman 3", Phone = "9990000005", Status = "Approved" }, default);
            var sent = ((UpdateBrandCommand)bus.Sent!).Request;
            Assert.Equal("9990000005", sent.Phone);
            Assert.Equal("Pending", sent.Status);
        }

        private static (ApartmentAvailabilityController c, Bus bus) Avail(string role, params int[] mine)
        {
            var rows = new List<ApartmentAvailability> { new() { Id = 1, ApartmentId = 7, IsSuspended = true } };
            var bus = new Bus();
            return (WithUser(new ApartmentAvailabilityController(bus, new AvailRepo(rows), new Home(mine)), role, "9990000001"), bus);
        }

        [Fact]
        public async Task A_listing_is_read_by_the_owner_or_admin_only()
        {
            var (owner, _) = Avail("ApartmentPartner", 7);
            var row = (await owner.ForApartment(7, default)).Value!;
            Assert.Equal(1, row.Id);
            Assert.True(row.IsSuspended);

            var (stranger, _) = Avail("ApartmentPartner", 8);
            Assert.IsType<NotFoundResult>((await stranger.ForApartment(7, default)).Result);

            var (admin, _) = Avail("Admin");
            Assert.Equal(1, (await admin.ForApartment(7, default)).Value!.Id);
        }

        [Fact]
        public async Task An_apartment_with_no_listing_yet_reads_as_everything_off()
        {
            var (admin, _) = Avail("Admin");
            var empty = (await admin.ForApartment(9, default)).Value!;
            Assert.Equal((0, 9, false, false), (empty.Id, empty.ApartmentId, empty.IsListingEnabled, empty.EnableEntireWeek));
        }

        [Fact]
        public async Task Availability_of_an_apartment_that_is_not_yours_cannot_be_changed()
        {
            var (c, bus) = Avail("ApartmentPartner", 8);
            var r = await c.Update(1, new AddApartmentAvailabilityRequest { ApartmentId = 8 }, default);
            Assert.Equal(403, Assert.IsType<ObjectResult>(r.Result).StatusCode);
            Assert.Null(bus.Sent);
        }

        [Fact]
        public async Task The_owner_changes_availability_but_not_the_apartment_or_the_suspension()
        {
            var (c, bus) = Avail("ApartmentPartner", 7, 8);
            await c.Update(1, new AddApartmentAvailabilityRequest { ApartmentId = 8, IsSuspended = false, IsListingEnabled = true }, default);
            var sent = ((UpdateApartmentAvailabilityCommand)bus.Sent!).Request;
            Assert.Equal(7, sent.ApartmentId);
            Assert.True(sent.IsSuspended);
            Assert.True(sent.IsListingEnabled);
        }

        [Fact]
        public async Task Admin_may_change_any_availability_and_a_missing_row_is_404()
        {
            var (c, bus) = Avail("Admin");
            await c.Update(1, new AddApartmentAvailabilityRequest { ApartmentId = 7, IsSuspended = false }, default);
            Assert.NotNull(bus.Sent);
            Assert.IsType<NotFoundResult>((await c.Update(99, new AddApartmentAvailabilityRequest(), default)).Result);
        }

        [Fact]
        public async Task Availability_can_be_added_only_for_your_own_apartment_and_listed_only_by_Admin()
        {
            var (stranger, bus1) = Avail("ApartmentPartner", 8);
            Assert.Equal(403, Assert.IsType<ObjectResult>((await stranger.Create(new AddApartmentAvailabilityRequest { ApartmentId = 7 }, default)).Result).StatusCode);
            Assert.Equal(403, Assert.IsType<ObjectResult>((await stranger.GetAll()).Result).StatusCode);
            Assert.Null(bus1.Sent);

            var (owner, bus2) = Avail("ApartmentPartner", 7);
            await owner.Create(new AddApartmentAvailabilityRequest { ApartmentId = 7, IsListingEnabled = true }, default);
            Assert.IsType<AddApartmentAvailabilityCommand>(bus2.Sent);
            Assert.Equal(403, Assert.IsType<ObjectResult>((await owner.GetAll()).Result).StatusCode);

            var (admin, bus3) = Avail("Admin");
            await admin.Create(new AddApartmentAvailabilityRequest { ApartmentId = 9 }, default);
            Assert.IsType<AddApartmentAvailabilityCommand>(bus3.Sent);
        }
    }
}
