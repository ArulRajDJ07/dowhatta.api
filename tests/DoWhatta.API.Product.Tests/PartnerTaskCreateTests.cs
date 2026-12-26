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

        [Theory]
        [InlineData("15:00", "10:00")]
        [InlineData("10:00", "10:00")]
        public async Task A_task_that_ends_before_it_starts_is_refused(string start, string end)
        {
            var (c, bus) = Make("Admin");
            var request = new AddPartnerTaskRequest { FieldPartnerId = 5, Title = "x", StartTime = TimeSpan.Parse(start), EndTime = TimeSpan.Parse(end) };

            var created = await c.Create(request, default);
            var updated = await c.Update(1, request, default);

            Assert.Equal(400, Assert.IsAssignableFrom<ObjectResult>(created.Result).StatusCode);
            Assert.Equal(400, Assert.IsAssignableFrom<ObjectResult>(updated.Result).StatusCode);
            Assert.Equal(0, bus.Sent);
        }

        [Fact]
        public async Task A_task_with_a_later_end_or_no_times_is_accepted()
        {
            var (c, bus) = Make("Admin");
            await c.Create(new AddPartnerTaskRequest { FieldPartnerId = 5, Title = "x", StartTime = TimeSpan.Parse("10:00"), EndTime = TimeSpan.Parse("15:00") }, default);
            await c.Create(new AddPartnerTaskRequest { FieldPartnerId = 5, Title = "x" }, default);

            Assert.Equal(2, bus.Sent);
        }

        [Fact]
        public void A_promotion_post_sent_without_a_status_is_Open()
        {
            Assert.Equal("Open", new DoWhatta.Platform.DTO.Features.PromotionPosts.Models.AddPromotionPostRequest().Status);
            var parsed = System.Text.Json.JsonSerializer.Deserialize<DoWhatta.Platform.DTO.Features.PromotionPosts.Models.AddPromotionPostRequest>("{\"brandId\":1,\"title\":\"t\",\"description\":\"d\"}");
            Assert.Equal("Open", parsed!.Status);
        }
    }
}
