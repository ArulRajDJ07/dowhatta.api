using System.Linq.Expressions;
using System.Security.Claims;
using AutoMapper;
using DoWhatta.API.Product.Apps.Konnet.Features.Brands;
using DoWhatta.API.Product.Apps.Konnet.Features.Home;
using DoWhatta.API.Product.Apps.Konnet.Features.PromotionPosts;
using DoWhatta.API.Product.Controllers.Konnet;
using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;
using DoWhatta.Platform.Data.Base;
using DoWhatta.Platform.DTO.Features.PromotionPosts.Models;
using DoWhatta.Platform.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace DoWhatta.API.Product.Tests
{
    public class CampaignAndBrandApprovalTests
    {
        private class Fake<T>(List<T> rows) : IBaseRepository<T> where T : BaseEntity
        {
            public List<T> Rows => rows;
            public Task<T> FindByIdAsync(long id, CancellationToken c = default) => Task.FromResult(rows.First(r => r.Id == id));
            public Task<IEnumerable<T>> FindAllAsync(Expression<Func<T, bool>> e, CancellationToken c = default) => Task.FromResult(rows.Where(e.Compile()));
            public Task<IEnumerable<T>> FindAllAsync(CancellationToken c = default) => Task.FromResult<IEnumerable<T>>(rows);
            public Task<T> FindorAddSync(Expression<Func<T, bool>> e, T p, CancellationToken c = default) => throw new NotSupportedException();
            public Task<T> AddAsync(T p, CancellationToken c = default) { p.Id = rows.Count + 1; rows.Add(p); return Task.FromResult(p); }
            public Task<T> UpdateAsync(T p, CancellationToken c = default) => Task.FromResult(p);
            public Task DeleteAsync(T p, CancellationToken c = default) => Task.CompletedTask;
        }
        private sealed class BrandRepo(List<Brand> r) : Fake<Brand>(r), IBrandRepository;
        private sealed class PostRepo(List<PromotionPost> r) : Fake<PromotionPost>(r), IPromotionPostRepository;
        private sealed class ReplyRepo(List<PromotionReply> r) : Fake<PromotionReply>(r), IPromotionReplyRepository;
        private sealed class AptRepo(List<Apartments> r) : Fake<Apartments>(r), IApartmentsRepository;

        private static KonnetCaller Caller(string role, string? mobile) =>
            KonnetCaller.From(new ClaimsPrincipal(new ClaimsIdentity(
                new[] { new Claim(ClaimTypes.Role, role) }.Concat(mobile is null ? [] : [new Claim(ClaimTypes.MobilePhone, mobile)]), "test")));

        private static T WithUser<T>(T controller, string role, string? mobile = null) where T : ControllerBase
        {
            var claims = new List<Claim> { new(ClaimTypes.Role, role) };
            if (mobile is not null) claims.Add(new(ClaimTypes.MobilePhone, mobile));
            controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, "test")) } };
            return controller;
        }

        // ---- brand approval -------------------------------------------------------------------------------

        private static BrandController BrandApi(List<Brand> rows, string role)
        {
            var mapper = new MapperConfiguration(c => c.AddProfile<BrandMapper>(), NullLoggerFactory.Instance).CreateMapper();
            return WithUser(new BrandController(null!, new BrandRepo(rows), mapper), role);
        }

        private static List<Brand> Brands() => new()
        {
            new() { Id = 1, BrandName = "Harman", Industry = "Goods", ContactName = "A", Email = "a@x", Phone = "9990000001", Status = "Pending" },
            new() { Id = 2, BrandName = "Pawsome", Industry = "Pets", ContactName = "B", Email = "b@x", Phone = "9990000002", Status = "Approved" },
            new() { Id = 3, BrandName = "Late", Industry = "Misc", ContactName = "C", Email = "c@x", Phone = "9990000003", Status = "Pending" }
        };

        [Fact]
        public async Task Only_admin_sees_pending_brands_and_only_pending_ones_oldest_first()
        {
            var rows = Brands();
            var denied = await BrandApi(rows, "BrandPartner").Pending(default);
            Assert.Equal(403, Assert.IsType<ObjectResult>(denied.Result).StatusCode);
            var list = (await BrandApi(rows, "Admin").Pending(default)).Value!;
            Assert.Equal(new[] { "Harman", "Late" }, list.Select(b => b.BrandName));
        }

        [Fact]
        public async Task Only_admin_can_approve_or_reject_a_brand()
        {
            var rows = Brands();
            Assert.Equal(403, Assert.IsType<ObjectResult>((await BrandApi(rows, "BrandPartner").Approve(1, default)).Result).StatusCode);
            Assert.Equal(403, Assert.IsType<ObjectResult>((await BrandApi(rows, "ApartmentPartner").Reject(1, default)).Result).StatusCode);
            Assert.Equal("Pending", rows[0].Status);

            Assert.Equal("Approved", (await BrandApi(rows, "Admin").Approve(1, default)).Value!.Status);
            Assert.Equal("Rejected", (await BrandApi(rows, "Admin").Reject(3, default)).Value!.Status);
            Assert.IsType<NotFoundResult>((await BrandApi(rows, "Admin").Approve(99, default)).Result);
        }

        // ---- campaign replies -----------------------------------------------------------------------------

        private sealed class World
        {
            public List<Brand> Brands = new()
            {
                new() { Id = 1, BrandName = "Harman", Industry = "Goods", Phone = "9990000001" },
                new() { Id = 2, BrandName = "Other", Industry = "Misc", Phone = "9990000002" }
            };
            public List<Apartments> Apartments = new()
            {
                new() { Id = 10, ApartmentName = "Komalia", ContactNumber = "9880000010" },
                new() { Id = 11, ApartmentName = "Lotus", ContactNumber = "9880000011" },
                new() { Id = 12, ApartmentName = "Lotus 2", ContactNumber = "9880000011" }
            };
            public List<PromotionPost> Posts = new()
            {
                new() { Id = 1, BrandId = 1, Title = "Summer", Description = "d", Status = "Open", BudgetMin = 50000, BudgetMax = 100000 },
                new() { Id = 2, BrandId = 2, Title = "Closed one", Description = "d", Status = "Closed" }
            };
            public List<PromotionReply> Replies = new();
            public PromotionRepliesService Service => new(new PostRepo(Posts), new ReplyRepo(Replies), new AptRepo(Apartments), new BrandRepo(Brands));
        }

        private static PromotionReplyRequest R(string d, string? m = null, int? apt = null) => new() { Decision = d, Message = m, ApartmentId = apt };

        [Fact]
        public async Task Apartment_partner_accepts_for_their_own_apartment_and_can_change_the_answer()
        {
            var w = new World();
            var komalia = Caller("ApartmentPartner", "9880000010");
            var first = await w.Service.Reply(komalia, 1, R("Accept"), default);
            Assert.True(first.Ok);
            Assert.Equal("Accepted", first.Value!.MyDecision);

            var second = await w.Service.Reply(komalia, 1, R("Negotiate", "Can we do 80k?"), default);
            Assert.Equal("Negotiating", second.Value!.MyDecision);
            Assert.Equal(2, second.Value.Replies.Count);
            Assert.Equal(PromotionReplyAuthors.Apartment, w.Replies[1].AuthorRole);
        }

        [Fact]
        public async Task Negotiate_needs_a_message_and_unknown_decisions_are_refused()
        {
            var w = new World();
            var komalia = Caller("ApartmentPartner", "9880000010");
            Assert.Equal(400, (await w.Service.Reply(komalia, 1, R("Negotiate"), default)).Status);
            Assert.Equal(400, (await w.Service.Reply(komalia, 1, R("Maybe"), default)).Status);
            Assert.Equal(400, (await w.Service.Reply(komalia, 1, R("Reject", new string('x', 1001)), default)).Status);
            Assert.Empty(w.Replies);
        }

        [Fact]
        public async Task Apartment_with_several_apartments_must_name_one_of_their_own()
        {
            var w = new World();
            var lotus = Caller("ApartmentPartner", "9880000011");
            Assert.Equal(400, (await w.Service.Reply(lotus, 1, R("Accept"), default)).Status);
            Assert.Equal(403, (await w.Service.Reply(lotus, 1, R("Accept", apt: 10), default)).Status);   // Komalia's, not theirs
            Assert.True((await w.Service.Reply(lotus, 1, R("Accept", apt: 12), default)).Ok);
            Assert.Equal(12, w.Replies.Single().ApartmentId);
        }

        [Fact]
        public async Task Brand_admin_field_partner_and_strangers_cannot_answer_for_an_apartment()
        {
            var w = new World();
            Assert.Equal(403, (await w.Service.Reply(Caller("BrandPartner", "9990000001"), 1, R("Accept", apt: 10), default)).Status);
            Assert.Equal(403, (await w.Service.Reply(Caller("Admin", "9000000000"), 1, R("Accept", apt: 10), default)).Status);
            Assert.Equal(404, (await w.Service.Reply(Caller("FieldPartner", "9880000010"), 1, R("Accept"), default)).Status);
            // An apartment partner whose number matches no apartment
            Assert.Equal(404, (await w.Service.Reply(Caller("ApartmentPartner", "9111111111"), 1, R("Accept"), default)).Status);
            // Role says apartment partner but the number is a brand's: no apartment, so no access
            Assert.Equal(404, (await w.Service.Reply(Caller("ApartmentPartner", "9990000001"), 1, R("Accept"), default)).Status);
            Assert.Empty(w.Replies);
        }

        [Fact]
        public async Task Closed_posts_take_no_replies_and_are_hidden_from_apartments_that_never_replied()
        {
            var w = new World();
            var komalia = Caller("ApartmentPartner", "9880000010");
            Assert.Equal(404, (await w.Service.Reply(komalia, 2, R("Accept"), default)).Status);
            Assert.DoesNotContain(await w.Service.ListFor(komalia, default), p => p.Id == 2);

            Assert.True((await w.Service.Reply(komalia, 1, R("Accept"), default)).Ok);
            w.Posts[0].Status = "Closed";
            Assert.Equal(409, (await w.Service.Reply(komalia, 1, R("Reject"), default)).Status);
            // They replied, so they still see it, but can no longer reply
            var details = (await w.Service.Details(komalia, 1, default)).Value!;
            Assert.False(details.CanReply);
            Assert.Equal("View only", details.Access);
        }

        [Fact]
        public async Task Only_the_posting_brand_comments_and_only_on_an_apartment_that_replied()
        {
            var w = new World();
            await w.Service.Reply(Caller("ApartmentPartner", "9880000010"), 1, R("Negotiate", "80k?"), default);

            var owner = Caller("BrandPartner", "9990000001");
            Assert.Equal(400, (await w.Service.Reply(owner, 1, R("Comment", "ok", apt: 11), default)).Status);   // Lotus never replied
            Assert.Equal(400, (await w.Service.Reply(owner, 1, R("Comment", "", apt: 10), default)).Status);
            var done = await w.Service.Reply(owner, 1, R("Comment", "Agreed at 80k", apt: 10), default);
            Assert.True(done.Ok);
            Assert.Equal(PromotionReplyAuthors.Brand, w.Replies.Last().AuthorRole);
            Assert.Equal("Negotiating", done.Value!.MyDecision ?? "Negotiating");   // a comment is not a decision

            var other = Caller("BrandPartner", "9990000002");
            Assert.Equal(404, (await w.Service.Reply(other, 1, R("Comment", "hi", apt: 10), default)).Status);
            // An apartment partner cannot post as the brand
            Assert.Equal(403, (await w.Service.Reply(Caller("ApartmentPartner", "9880000010"), 1, R("Comment", "hi", apt: 10), default)).Status);
        }

        [Fact]
        public async Task Each_caller_sees_only_their_own_conversations()
        {
            var w = new World();
            await w.Service.Reply(Caller("ApartmentPartner", "9880000010"), 1, R("Accept"), default);
            await w.Service.Reply(Caller("ApartmentPartner", "9880000011"), 1, R("Reject", "No slots", 11), default);

            Assert.Single((await w.Service.Details(Caller("ApartmentPartner", "9880000010"), 1, default)).Value!.Replies);
            Assert.Equal(2, (await w.Service.Details(Caller("BrandPartner", "9990000001"), 1, default)).Value!.Replies.Count);
            Assert.Equal(2, (await w.Service.Details(Caller("Admin", "9000000000"), 1, default)).Value!.Replies.Count);
            Assert.Equal(404, (await w.Service.Details(Caller("BrandPartner", "9990000002"), 1, default)).Status);
            Assert.Equal("Can reply", (await w.Service.Details(Caller("ApartmentPartner", "9880000010"), 1, default)).Value!.Access);
            Assert.Equal("Can comment", (await w.Service.Details(Caller("BrandPartner", "9990000001"), 1, default)).Value!.Access);
            Assert.Equal("View only", (await w.Service.Details(Caller("Admin", "9000000000"), 1, default)).Value!.Access);

            Assert.Equal(new[] { 1 }, (await w.Service.ListFor(Caller("BrandPartner", "9990000001"), default)).Select(p => p.Id));
            Assert.Equal(new[] { 2, 1 }, (await w.Service.ListFor(Caller("Admin", null), default)).Select(p => p.Id));
            Assert.Empty(await w.Service.ListFor(Caller("FieldPartner", "9880000010"), default));
            var row = (await w.Service.ListFor(Caller("ApartmentPartner", "9880000010"), default)).Single();
            Assert.Equal("Accepted", row.MyDecision);
            Assert.Equal("₹50,000 - ₹100,000", row.Budget);
        }

        [Fact]
        public async Task Brand_comment_box_sends_no_decision_and_that_means_a_comment()
        {
            var w = new World();
            await w.Service.Reply(Caller("ApartmentPartner", "9880000010"), 1, R("Negotiate", "80k?"), default);
            var owner = Caller("BrandPartner", "9990000001");
            Assert.Equal("Can comment", (await w.Service.Details(owner, 1, default)).Value!.Access);
            var done = await w.Service.Reply(owner, 1, new PromotionReplyRequest { Message = "Agreed", ApartmentId = 10 }, default);
            Assert.True(done.Ok);
            Assert.Equal(PromotionDecisions.Comment, w.Replies.Last().Decision);
            // An apartment partner sending no decision is still refused
            Assert.Equal(400, (await w.Service.Reply(Caller("ApartmentPartner", "9880000010"), 1, new PromotionReplyRequest { Message = "hi" }, default)).Status);
        }

        // ---- who may post / change a promotion ---------------------------------------------------------------

        private static PromotionPostController PostApi(World w, string role, string? mobile) =>
            WithUser(new PromotionPostController(null!, w.Service, new PostRepo(w.Posts), new BrandRepo(w.Brands)), role, mobile);

        [Theory]
        [InlineData("Pending")]
        [InlineData("Rejected")]
        public async Task A_brand_that_is_not_approved_cannot_post(string status)
        {
            var w = new World();
            w.Brands[0].Status = status;
            var result = await PostApi(w, "BrandPartner", "9990000001").Create(new() { Title = "t", Description = "d", Status = "Open" }, default);
            Assert.Equal(403, Assert.IsType<ObjectResult>(result.Result).StatusCode);
        }

        [Fact]
        public async Task A_brand_cannot_change_another_brands_promotion()
        {
            var w = new World();
            var asOther = PostApi(w, "BrandPartner", "9990000002");
            var result = await asOther.Update(1, new() { Title = "Hijack", Description = "d", Status = "Open" }, default);
            Assert.Equal(403, Assert.IsType<ObjectResult>(result.Result).StatusCode);

            var noProfile = await PostApi(w, "BrandPartner", "9111111111").Create(new() { BrandId = 1, Title = "t", Description = "d", Status = "Open" }, default);
            Assert.Equal(403, Assert.IsType<ObjectResult>(noProfile.Result).StatusCode);
        }
    }
}
