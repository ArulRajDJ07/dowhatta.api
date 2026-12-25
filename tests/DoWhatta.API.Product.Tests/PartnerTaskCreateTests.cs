using System.Reflection;
using System.Security.Claims;
using DoWhatta.API.Product.Controllers.Konnet;
using DoWhatta.Platform.DTO.Features.PartnerTasks.Models;
using DoWhatta.Platform.Entities;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;
using Xunit;

namespace DoWhatta.API.Product.Tests
{
    /// <summary>POST partnertask: only an Admin gives out tasks. A field partner moves their own on with PATCH {id}/status.</summary>
    public class PartnerTaskCreateTests
    {
        private class PartnersProxy : DispatchProxy
        {
            protected override object? Invoke(MethodInfo? m, object?[]? args) =>
                m!.Name == "FindAllAsync"
                    ? Task.FromResult<IEnumerable<FieldPartner>>([new FieldPartner { Id = 5, ApprovalStatus = ApprovalStatuses.Approved }])
                    : throw new NotSupportedException(m.Name);
        }

        private sealed class Bus : IMediator
        {
            public int Sent;
            public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken ct = default) { Sent++; return Task.FromResult(default(TResponse)!); }
            public Task<object?> Send(object request, CancellationToken ct = default) => throw new NotSupportedException();
            public IAsyncEnumerable<TResponse> CreateStream<TResponse>(IStreamRequest<TResponse> r, CancellationToken ct = default) => throw new NotSupportedException();
            public IAsyncEnumerable<object?> CreateStream(object r, CancellationToken ct = default) => throw new NotSupportedException();
            public Task Publish(object n, CancellationToken ct = default) => Task.CompletedTask;
            public Task Publish<TNotification>(TNotification n, CancellationToken ct = default) where TNotification : INotification => Task.CompletedTask;
            public Task Send<TRequest>(TRequest r, CancellationToken ct = default) where TRequest : IRequest => Task.CompletedTask;
        }

        private static (PartnerTaskController c, Bus bus) Make(params string[] roles)
        {
            var bus = new Bus();
            var partners = DispatchProxy.Create<IFieldPartnerRepository, PartnersProxy>();
            var c = new PartnerTaskController(bus, null!, null!, partners, null!)
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = new DefaultHttpContext
                    {
                        User = new ClaimsPrincipal(new ClaimsIdentity(roles.Select(r => new Claim(ClaimTypes.Role, r)), "test"))
                    }
                }
            };
            return (c, bus);
        }

        [Theory]
        [InlineData("FieldPartner")]
        [InlineData("ApartmentPartner")]
        [InlineData("BrandPartner")]
        [InlineData("")]
        public async Task Only_an_admin_can_create_a_task(string role)
        {
            var (c, bus) = Make(role.Length == 0 ? [] : [role]);
            var result = await c.Create(new AddPartnerTaskRequest { FieldPartnerId = 5, Title = "x" }, default);

            Assert.Equal(StatusCodes.Status403Forbidden, Assert.IsType<ObjectResult>(result.Result).StatusCode);
            Assert.Equal(0, bus.Sent);
        }

        [Fact]
        public async Task An_admin_still_creates_a_task_for_an_approved_partner()
        {
            var (c, bus) = Make("Admin");
            await c.Create(new AddPartnerTaskRequest { FieldPartnerId = 5, Title = "x" }, default);

            Assert.Equal(1, bus.Sent);
        }
    }
}
