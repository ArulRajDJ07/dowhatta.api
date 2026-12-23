using DoWhatta.API.Product.Data;
using DoWhatta.Platform.Core.Common;
using DoWhatta.Platform.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Primitives;
using Xunit;

namespace DoWhatta.API.Product.Tests
{
    /// <summary>Another organization's records are invisible to the caller, so a write on one answers "not found" (404).</summary>
    public class TenantTests
    {
        private sealed class Caller(long? org) : IUserContextProvider
        {
            public Dictionary<string, StringValues> Headers => new();
            public UserIdentity GetUserIdentity() => new(1, "u@example.com");
            public long? OrganizationId => org;
            public string? CorrelationId => null;
        }

        private static DoWhattaProductDBContext Db(SqliteConnection c, long? org) =>
            new(new DbContextOptionsBuilder<DoWhattaProductDBContext>().UseSqlite(c).Options, new Caller(org));

        [Fact]
        public async Task Org2_cannot_see_or_change_an_org1_task_and_inserts_take_the_token_org()
        {
            using var conn = new SqliteConnection("DataSource=:memory:");
            conn.Open();
            using (var setup = Db(conn, 1)) await setup.Database.EnsureCreatedAsync();

            int id;
            using (var org1 = Db(conn, 1))
            {
                // OrganizationId in the object is a lie on purpose: the context must stamp the token's org.
                var task = new PartnerTask { OrganizationId = 99, FieldPartnerId = 1, Title = "t", TaskType = "Visit", ScheduledDate = DateTime.Today, Status = "Pending" };
                org1.Add(task);
                await org1.SaveChangesAsync();
                id = task.Id;
                Assert.Equal(1, task.OrganizationId);
            }

            using (var org2 = Db(conn, 2))
                Assert.Null(await org2.Set<PartnerTask>().FirstOrDefaultAsync(t => t.Id == id));
            using (var org1 = Db(conn, 1))
                Assert.NotNull(await org1.Set<PartnerTask>().FirstOrDefaultAsync(t => t.Id == id));
        }
    }
}
