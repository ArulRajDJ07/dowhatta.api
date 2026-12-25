using System.Linq.Expressions;
using System.Security.Claims;
using System.Text.Json;
using AutoMapper;
using DoWhatta.API.Product.Apps.Konnet.Features.FieldPartners;
using DoWhatta.API.Product.Apps.Konnet.Features.FieldPartners.Mapper;
using DoWhatta.API.Product.Controllers.Konnet;
using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;
using DoWhatta.Platform.DTO.Features.PartnerTasks.Models;
using DoWhatta.Platform.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace DoWhatta.API.Product.Tests
{
    public class ApprovalTests
    {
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

        private static T WithUser<T>(T controller, params string[] roles) where T : ControllerBase
        {
            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(roles.Select(r => new Claim(ClaimTypes.Role, r)), "test")) }
            };
            return controller;
        }

        [Fact]
        public async Task Self_registered_partner_starts_pending_and_cannot_change_own_status()
        {
            var rows = new List<FieldPartner>();
            var service = Service(rows);
            await service.PatchMine("9990000011", JsonDocument.Parse("{\"VehicleType\":\"Bike\"}").RootElement);
            Assert.Equal("Pending", rows[0].ApprovalStatus);

            await Assert.ThrowsAsync<System.ComponentModel.DataAnnotations.ValidationException>(() =>
                service.PatchMine("9990000011", JsonDocument.Parse("{\"ApprovalStatus\":\"Approved\"}").RootElement));
            await Assert.ThrowsAsync<System.ComponentModel.DataAnnotations.ValidationException>(() =>
                service.Patch(1, JsonDocument.Parse("{\"approvalStatus\":\"Approved\"}").RootElement));
            Assert.Equal("Pending", rows[0].ApprovalStatus);
        }

        [Fact]
        public async Task Only_admin_can_approve_or_reject()
        {
            var rows = new List<FieldPartner> { new() { Id = 1, MobileNumber = "9990000011" } };
            var asPartner = WithUser(new global::FieldPartnerController(null!, Service(rows), null!), "FieldPartner");
            var denied = await asPartner.Approve(1, default);
            Assert.Equal(403, Assert.IsType<ObjectResult>(denied.Result).StatusCode);
            Assert.Equal("Pending", rows[0].ApprovalStatus);

            var asAdmin = WithUser(new global::FieldPartnerController(null!, Service(rows), null!), "Admin");
            Assert.Equal("Approved", (await asAdmin.Approve(1, default)).Value!.ApprovalStatus);
            Assert.Equal("Rejected", (await asAdmin.Reject(1, default)).Value!.ApprovalStatus);
        }

        [Fact]
        public async Task Only_admin_can_create_or_change_a_partner_by_id()
        {
            var rows = new List<FieldPartner> { new() { Id = 1, MobileNumber = "9990000011", BankName = "SBI" } };
            var changes = JsonDocument.Parse("{\"BankName\":\"Other\"}").RootElement;
            foreach (var role in new[] { "FieldPartner", "ApartmentPartner", "BrandPartner" })
            {
                var c = WithUser(new global::FieldPartnerController(null!, Service(rows), null!), role);
                Assert.Equal(403, Assert.IsType<ObjectResult>((await c.Create(new(), default)).Result).StatusCode);
                Assert.Equal(403, Assert.IsType<ObjectResult>((await c.Update(1, new())).Result).StatusCode);
                Assert.Equal(403, Assert.IsType<ObjectResult>((await c.Patch(1, changes, default)).Result).StatusCode);
            }
            Assert.Single(rows);
            Assert.Equal("SBI", rows[0].BankName);

            var admin = WithUser(new global::FieldPartnerController(null!, Service(rows), null!), "Admin");
            Assert.Null((await admin.Patch(1, changes, default)).Result);
            Assert.Equal("Other", rows[0].BankName);
        }

        [Fact]
        public async Task Only_admin_can_rewrite_a_task()
        {
            var rows = new List<FieldPartner> { new() { Id = 1, ApprovalStatus = "Approved" } };
            foreach (var role in new[] { "FieldPartner", "ApartmentPartner", "BrandPartner" })
            {
                var c = WithUser(new PartnerTaskController(null!, null!, null!, new Repo(rows), null!), role);
                var denied = await c.Update(5, new AddPartnerTaskRequest { FieldPartnerId = 1 }, default);
                Assert.Equal(403, Assert.IsType<ObjectResult>(denied.Result).StatusCode);
            }
        }

        [Fact]
        public async Task Only_admin_can_list_or_delete_partners()
        {
            var rows = new List<FieldPartner> { new() { Id = 1, MobileNumber = "9990000011" } };
            foreach (var role in new[] { "FieldPartner", "ApartmentPartner", "BrandPartner" })
            {
                var c = WithUser(new global::FieldPartnerController(null!, Service(rows), null!), role);
                Assert.Equal(403, Assert.IsType<ObjectResult>((await c.GetAll()).Result).StatusCode);
                Assert.Equal(403, Assert.IsType<ObjectResult>((await c.Delete(1)).Result).StatusCode);
            }
            Assert.Single(rows);
        }

        [Fact]
        public async Task Tasks_go_only_to_approved_partners()
        {
            var rows = new List<FieldPartner>
            {
                new() { Id = 1, ApprovalStatus = "Approved" }, new() { Id = 2, ApprovalStatus = "Pending" },
                new() { Id = 3, ApprovalStatus = "Rejected" }
            };
            var controller = WithUser(new PartnerTaskController(null!, null!, null!, new Repo(rows), null!), "Admin");
            foreach (var id in new[] { 2, 3, 99 })
            {
                var result = await controller.Create(new AddPartnerTaskRequest { FieldPartnerId = id }, default);
                var problem = Assert.IsAssignableFrom<ObjectResult>(result.Result);
                Assert.Equal(400, problem.StatusCode);
                Assert.Contains("FieldPartnerId", Assert.IsAssignableFrom<ValidationProblemDetails>(problem.Value).Errors.Keys);
            }
        }

        [Fact]
        public async Task Pending_list_is_admin_only_and_names_nameless_partners_by_mobile()
        {
            var rows = new List<FieldPartner>
            {
                new() { Id = 1, FullName = "Asha", City = "Pune", MobileNumber = "9990000001", ApprovalStatus = "Pending" },
                new() { Id = 2, FullName = "", MobileNumber = "9990000002", ApprovalStatus = "Pending" },
                new() { Id = 3, FullName = "Done", ApprovalStatus = "Approved" },
                new() { Id = 4, FullName = "No", ApprovalStatus = "Rejected" }
            };
            var denied = await WithUser(new global::FieldPartnerController(null!, Service(rows), null!), "FieldPartner").Pending(default);
            Assert.Equal(403, Assert.IsType<ObjectResult>(denied.Result).StatusCode);

            var list = (await WithUser(new global::FieldPartnerController(null!, Service(rows), null!), "Admin").Pending(default)).Value!;
            Assert.Equal(new[] { "Asha", "9990000002" }, list.Select(p => p.Name));
            Assert.Equal("Pune", list[0].City);
        }
    }
}
