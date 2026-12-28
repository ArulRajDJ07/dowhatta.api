using System.Linq.Expressions;
using AutoMapper;
using DoWhatta.API.Product.Apps.Konnet.Features.FieldPartners;
using DoWhatta.API.Product.Apps.Konnet.Features.FieldPartners.Mapper;
using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;
using DoWhatta.Platform.Entities;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace DoWhatta.API.Product.Tests
{
    /// <summary>The partner type the Admin screens read is always Standard or Trusted, never blank.</summary>
    public class PartnerTypeListTests
    {
        private sealed class Repo(List<FieldPartner> rows) : IFieldPartnerRepository
        {
            public Task<FieldPartner> FindByIdAsync(long id, CancellationToken c = default) => Task.FromResult(rows.First(r => r.Id == id));
            public Task<IEnumerable<FieldPartner>> FindAllAsync(Expression<Func<FieldPartner, bool>> e, CancellationToken c = default) => Task.FromResult(rows.Where(e.Compile()));
            public Task<IEnumerable<FieldPartner>> FindAllAsync(CancellationToken c = default) => Task.FromResult<IEnumerable<FieldPartner>>(rows);
            public Task<FieldPartner> FindorAddSync(Expression<Func<FieldPartner, bool>> e, FieldPartner p, CancellationToken c = default) => throw new NotSupportedException();
            public Task<FieldPartner> AddAsync(FieldPartner p, CancellationToken c = default) => throw new NotSupportedException();
            public Task<FieldPartner> UpdateAsync(FieldPartner p, CancellationToken c = default) => Task.FromResult(p);
            public Task DeleteAsync(FieldPartner p, CancellationToken c = default) => Task.CompletedTask;
        }

        private static FieldPartnerProfileService Service(List<FieldPartner> rows) =>
            new(new Repo(rows), new MapperConfiguration(c => c.AddProfile<FieldPartnerMapper>(), NullLoggerFactory.Instance).CreateMapper());

        [Fact]
        public async Task The_admin_list_always_has_a_partner_type()
        {
            var rows = new List<FieldPartner>
            {
                new() { Id = 1, FullName = "A", PartnerType = null! }, new() { Id = 2, FullName = "B", PartnerType = "" },
                new() { Id = 3, FullName = "C", PartnerType = "trusted" }, new() { Id = 4, FullName = "D" }
            };
            var list = await Service(rows).ListForAdmin();
            Assert.All(list, i => Assert.Contains(i.PartnerType, new[] { "Standard", "Trusted" }));
            Assert.Equal(["Standard", "Standard", "Trusted", "Standard"], list.OrderBy(i => i.Id).Select(i => i.PartnerType));
        }

        [Fact]
        public async Task Setting_the_type_returns_it_and_rejects_anything_else()
        {
            var rows = new List<FieldPartner> { new() { Id = 1, PartnerType = null! } };
            Assert.Equal("Trusted", (await Service(rows).SetPartnerType(1, "trusted")).PartnerType);
            await Assert.ThrowsAnyAsync<Exception>(() => Service(rows).SetPartnerType(1, "Boss"));
            Assert.Equal("Standard", (await Service(new List<FieldPartner> { new() { Id = 1, PartnerType = "" } }).SetPartnerType(1, "Standard")).PartnerType);
        }
    }
}
