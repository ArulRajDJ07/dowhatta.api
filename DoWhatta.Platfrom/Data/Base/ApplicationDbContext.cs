using DoWhatta.Platform.Data.Common;
using DoWhatta.Platform.Entities;
using Microsoft.EntityFrameworkCore;
using System.Reflection;

namespace DoWhatta.Platform.Data.Base
{
    public abstract class ApplicationDbContext : DbContext
    {
        /// <summary>Name of the query filter that hides soft-deleted rows; pass it to IgnoreQueryFilters to see them.</summary>
        public const string SoftDeleteFilter = "SoftDelete";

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

        /// <summary>
        /// Hides rows whose <see cref="ISoftDeletable.IsDeleted"/> is set from every query of this context.
        /// Call at the end of OnModelCreating, after the entity configurations are applied.
        /// </summary>
        protected static void ApplySoftDeleteFilters(ModelBuilder modelBuilder)
        {
            foreach (var entityType in modelBuilder.Model.GetEntityTypes()
                         .Where(t => typeof(ISoftDeletable).IsAssignableFrom(t.ClrType))
                         .ToList())
            {
                typeof(ApplicationDbContext)
                    .GetMethod(nameof(ApplySoftDeleteFilter), BindingFlags.NonPublic | BindingFlags.Static)!
                    .MakeGenericMethod(entityType.ClrType)
                    .Invoke(null, [modelBuilder]);
            }
        }

        private static void ApplySoftDeleteFilter<TEntity>(ModelBuilder modelBuilder)
            where TEntity : class, ISoftDeletable
        {
            modelBuilder.Entity<TEntity>().Property(e => e.IsDeleted).HasDefaultValue(false);
            modelBuilder.Entity<TEntity>().HasQueryFilter(SoftDeleteFilter, e => !e.IsDeleted);
        }

        private void UpdateAuditTimestamps()
        {
            var entries = ChangeTracker.Entries()
                .Where(e =>
                    e.State == EntityState.Added ||
                    e.State == EntityState.Modified ||
                    e.State == EntityState.Deleted);

            var now = DateTimeOffset.UtcNow;
            foreach (var entry in entries)
            {
                if (entry.Metadata.FindProperty(DatabaseConstants.ModifiedAt) is not null)
                    entry.Property(DatabaseConstants.ModifiedAt).CurrentValue = now;

                // CreatedAt is set once, on insert.
                if (entry.State == EntityState.Added && entry.Metadata.FindProperty(DatabaseConstants.CreatedAt) is not null
                    && entry.Property(DatabaseConstants.CreatedAt).CurrentValue is null)
                    entry.Property(DatabaseConstants.CreatedAt).CurrentValue = now;
            }
        }
    }
}
