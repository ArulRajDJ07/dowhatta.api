using System.Linq.Expressions;
using System.Reflection;
using System.Security.Claims;
using AutoMapper;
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
using Xunit;

namespace DoWhatta.API.Product.Tests
{
    /// <summary>Add and edit by a Standard or Trusted field partner: the approval status, and that the change trail sees both.</summary>
    public class TrustedPartnerApartmentTests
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
            public FieldPartner? Partner;
            protected override object? Invoke(MethodInfo? m, object?[]? args) => m!.Name switch
            {
                "MyApartments" => Task.FromResult(new List<Apartments> { new() { Id = 5 } }),
                "FindFieldPartner" => Task.FromResult(Partner),
                _ => throw new NotSupportedException(m.Name)
            };
        }

        private class LogProxy : DispatchProxy
        {
            public List<string> Calls = [];
            protected override object? Invoke(MethodInfo? m, object?[]? args)
            {
                if (m!.Name == "Snapshot") return new Dictionary<string, string?>();
                Calls.Add(m.Name);
                return Task.CompletedTask;
            }
        }

        private sealed class Bus(List<Apartments> rows) : IMediator
        {
            public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken ct = default)
            {
                if (request is AddApartmentsCommand) rows.Add(new Apartments { Id = 5, ApartmentName = "New" });   // as the database creates it: Approved
                return Task.FromResult((TResponse)(object)new ApartmentsResponse { Id = 5 });
            }
            public Task<object?> Send(object request, CancellationToken ct = default) => throw new NotSupportedException();
            public IAsyncEnumerable<TResponse> CreateStream<TResponse>(IStreamRequest<TResponse> r, CancellationToken ct = default) => throw new NotSupportedException();
            public IAsyncEnumerable<object?> CreateStream(object r, CancellationToken ct = default) => throw new NotSupportedException();
            public Task Publish(object n, CancellationToken ct = default) => Task.CompletedTask;
            public Task Publish<TNotification>(TNotification n, CancellationToken ct = default) where TNotification : INotification => Task.CompletedTask;
            public Task Send<TRequest>(TRequest r, CancellationToken ct = default) where TRequest : IRequest => Task.CompletedTask;
        }

        private static (global::ApartmentsController c, List<Apartments> rows, LogProxy log) Make(string type)
        {
            var rows = new List<Apartments>();
            var home = DispatchProxy.Create<IKonnetHomeService, HomeProxy>();
            ((HomeProxy)(object)home).Partner = new FieldPartner { Id = 3, FullName = "Asha", PartnerType = type, ApprovalStatus = ApprovalStatuses.Approved };
            var logProxy = DispatchProxy.Create<IApartmentChangeLog, LogProxy>();
            var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Files:Root"] = Path.GetTempPath() }).Build();
            var photos = new ApartmentPhotos(new FileStore(config, null!, new Ctx()), new Repo(rows), home);
            var mapper = new MapperConfiguration(cfg => cfg.CreateMap<Apartments, ApartmentsResponse>(), Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance).CreateMapper();
            var c = new global::ApartmentsController(new Bus(rows), home, new Repo(rows), mapper, photos, logProxy);
            c.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Role, KonnetCaller.FieldPartner), new Claim(ClaimTypes.MobilePhone, "9990000002")], "test")) }
            };
            return (c, rows, (LogProxy)(object)logProxy);
        }

        [Fact]
        public async Task A_standard_partners_new_apartment_waits_for_approval_and_is_in_the_trail()
        {
            var (c, rows, log) = Make(PartnerTypes.Standard);
            await c.Create(new AddApartmentsRequest { ApartmentName = "New" }, default);
            Assert.Equal(ApprovalStatuses.Pending, rows.Single().ApprovalStatus);
            Assert.Equal(3, rows.Single().FieldPartnerID);
            Assert.Equal(["RecordAdded"], log.Calls);
        }

        [Fact]
        public async Task A_trusted_partners_new_apartment_is_approved_at_once_and_is_in_the_trail()
        {
            var (c, rows, log) = Make(PartnerTypes.Trusted);
            await c.Create(new AddApartmentsRequest { ApartmentName = "New" }, default);
            Assert.Equal(ApprovalStatuses.Approved, rows.Single().ApprovalStatus);
            Assert.Equal(3, rows.Single().FieldPartnerID);
            Assert.Equal(["RecordAdded"], log.Calls);
        }

        [Fact]
        public async Task A_trusted_partners_edit_keeps_the_status_and_is_in_the_trail()
        {
            var (c, rows, log) = Make(PartnerTypes.Trusted);
            rows.Add(new Apartments { Id = 5, ApartmentName = "New", ApprovalStatus = ApprovalStatuses.Approved });
            await c.Update(5, new AddApartmentsRequest { ApartmentName = "Renamed" }, default);
            Assert.Equal(ApprovalStatuses.Approved, rows.Single().ApprovalStatus);
            Assert.Equal(["RecordUpdated"], log.Calls);
        }
    }
}
