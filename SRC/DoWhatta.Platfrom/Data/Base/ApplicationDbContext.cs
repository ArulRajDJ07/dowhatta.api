using DoWhatta.Platform.Data.Common;
using Microsoft.EntityFrameworkCore;

namespace DoWhatta.Platform.Data.Base
{
    public abstract class ApplicationDbContext : DbContext
    {
        protected ApplicationDbContext(DbContextOptions options)
            : base(options)
        {
        }

        public override int SaveChanges()
        {
            UpdateAuditTimestamps();
            return base.SaveChanges();
        }

        public override Task<int> SaveChangesAsync(
            CancellationToken cancellationToken = default)
        {
            UpdateAuditTimestamps();
            return base.SaveChangesAsync(cancellationToken);
        }

        private void UpdateAuditTimestamps()
        {
            var entries = ChangeTracker.Entries()
                .Where(e =>
                    e.State == EntityState.Added ||
                    e.State == EntityState.Modified ||
                    e.State == EntityState.Deleted);

            foreach (var entry in entries)
            {
                entry.Property(DatabaseConstants.ModifiedAt)
                     .CurrentValue = DateTimeOffset.UtcNow;
            }
        }
    }
}
