using System.Linq.Expressions;
using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.API.Studio;
using DoWhatta.API.Studio.AiBuilder;
using DoWhatta.Platform.Core.Common;
using DoWhatta.Platform.Entities;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Primitives;
using Xunit;

namespace DoWhatta.API.Platform.Tests
{
    /// <summary>A caller may work on the drafts of their own organization's products only; everything else is the same 404.</summary>
    public class StudioProductAccessTests
    {
        private sealed class Products(params (int Id, int Org)[] rows) : IProductRepository
        {
            public Task<Product?> FindByProductID(int organization, int? productId) =>
                Task.FromResult(rows.Where(r => r.Org == organization && r.Id == productId).Select(r => new Product { Id = r.Id, OrganizationID = r.Org }).FirstOrDefault());
            public Task<List<Product>> GetallProductByOrganization(int organizationId) => throw new NotSupportedException();
            public Task<Product> FindByIdAsync(long ID, CancellationToken c = default) => throw new NotSupportedException();
            public Task<IEnumerable<Product>> FindAllAsync(Expression<Func<Product, bool>> e, CancellationToken c = default) => throw new NotSupportedException();
            public Task<IEnumerable<Product>> FindAllAsync(CancellationToken c = default) => throw new NotSupportedException();
            public Task<Product> FindorAddSync(Expression<Func<Product, bool>> e, Product p, CancellationToken c = default) => throw new NotSupportedException();
            public Task<Product> AddAsync(Product p, CancellationToken c = default) => throw new NotSupportedException();
            public Task<Product> UpdateAsync(Product p, CancellationToken c = default) => throw new NotSupportedException();
            public Task DeleteAsync(Product p, CancellationToken c = default) => throw new NotSupportedException();
        }

        private sealed class Caller(long? org) : IUserContextProvider
        {
            public Dictionary<string, StringValues> Headers => new();
            public UserIdentity GetUserIdentity() => throw new NotSupportedException();
            public long? OrganizationId => org;
            public string? CorrelationId => null;
        }

        private sealed class Denied : IStudioProductAccess
        {
            public Task EnsureAsync(int productId, CancellationToken ct = default) => throw new KeyNotFoundException();
        }

        private static StudioProductAccess Access(long? org) => new(new Products((4, 1), (9, 2)), new Caller(org));

        [Fact]
        public async Task A_product_of_the_callers_organization_is_allowed() => await Access(1).EnsureAsync(4);

        [Theory]
        [InlineData(9)]    // another organization's product
        [InlineData(77)]   // no such product
        public async Task Another_organizations_or_an_unknown_product_is_a_404(int productId) =>
            await Assert.ThrowsAsync<KeyNotFoundException>(() => Access(1).EnsureAsync(productId));

        [Theory]
        [InlineData(null)]
        [InlineData(0L)]
        [InlineData(-1L)]
        public async Task A_token_without_an_organization_gets_the_same_404(long? org) =>
            await Assert.ThrowsAsync<KeyNotFoundException>(() => Access(org).EnsureAsync(4));

        [Fact]
        public async Task Every_draft_operation_asks_before_it_touches_anything_else()
        {
            // All other dependencies are null: reaching any of them would throw NullReferenceException instead.
            var service = new AiDraftService(null!, null!, null!, null!, null!, null!, new Caller(1), new Denied(), NullLogger<AiDraftService>.Instance);
            await Assert.ThrowsAsync<KeyNotFoundException>(() => service.List(4, null));
            await Assert.ThrowsAsync<KeyNotFoundException>(() => service.Get(4, 1));
            await Assert.ThrowsAsync<KeyNotFoundException>(() => service.Create(4, new CreateDraftRequest { Ask = "x" }));
            await Assert.ThrowsAsync<KeyNotFoundException>(() => service.Check(4, 1));
            await Assert.ThrowsAsync<KeyNotFoundException>(() => service.RemoveItem(4, 1, 1));
            await Assert.ThrowsAsync<KeyNotFoundException>(() => service.Approve(4, 1, new ReviewRequest()));
            await Assert.ThrowsAsync<KeyNotFoundException>(() => service.Reject(4, 1, new ReviewRequest()));
        }
    }
}
