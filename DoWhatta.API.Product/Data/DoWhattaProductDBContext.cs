using DoWhatta.Platform.Entities;
using DoWhatta.Platform.Core.Common;
using DoWhatta.Platform.Data.Base;
using DoWhatta.Platform.Data.Common;
using DoWhatta.Platform.Data.Marker;
using DoWhatta.Platform.Entities.Authorization;
using Microsoft.EntityFrameworkCore;
using System.Reflection;

namespace DoWhatta.API.Product.Data
{
    public class DoWhattaProductDBContext : ApplicationDbContext
    {
        private readonly IUserContextProvider _currentContextProvider;

        public DoWhattaProductDBContext(
            DbContextOptions<DoWhattaProductDBContext> options,
            IUserContextProvider currentContextProvider)
            : base(options)
        {
            _currentContextProvider = currentContextProvider;
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            var markerType = typeof(IProductDbContextMarker);

            modelBuilder.ApplyConfigurationsFromAssembly(
                Assembly.GetExecutingAssembly(),
                type =>
                    type.GetInterfaces().Any(i =>
                        i.IsGenericType &&
                        i.GetGenericTypeDefinition() == typeof(IEntityTypeConfiguration<>)) &&
                    markerType.IsAssignableFrom(type)
            );

            // Each caller only sees rows of their own organization (org_id claim). No token org = no rows.
            foreach (var entityType in modelBuilder.Model.GetEntityTypes()
                         .Where(t => typeof(IOrganizationScoped).IsAssignableFrom(t.ClrType)))
            {
                typeof(DoWhattaProductDBContext)
                    .GetMethod(nameof(ApplyOrganizationFilter), BindingFlags.NonPublic | BindingFlags.Instance)!
                    .MakeGenericMethod(entityType.ClrType)
                    .Invoke(this, [modelBuilder]);
            }

            ApplySoftDeleteFilters(modelBuilder);
        }

        /// <summary>Name of the organization query filter (named, so it combines with the soft-delete filter).</summary>
        public const string OrganizationFilter = "Organization";

        private int? CurrentOrganizationId => (int?)_currentContextProvider.OrganizationId;

        private void ApplyOrganizationFilter<TEntity>(ModelBuilder modelBuilder)
            where TEntity : class, IOrganizationScoped
        {
            modelBuilder.Entity<TEntity>().HasQueryFilter(OrganizationFilter, e => e.OrganizationId == CurrentOrganizationId);
        }

        public override int SaveChanges()
        {
            ApplyAudit();
            return base.SaveChanges();
        }

        public override async Task<int> SaveChangesAsync(
            CancellationToken cancellationToken = default)
        {
            ApplyAudit();
            return await base.SaveChangesAsync(cancellationToken);
        }

        // New organization-scoped rows always take the caller's org from the token, never from the request.
        private void ApplyOrganizationScope()
        {
            var added = ChangeTracker.Entries<IOrganizationScoped>()
                .Where(e => e.State == EntityState.Added)
                .ToList();
            if (added.Count == 0) return;

            var orgId = _currentContextProvider.OrganizationId
                ?? throw new InvalidOperationException("The caller's token has no org_id claim, so the organization of the new record is unknown.");

            foreach (var entry in added)
                entry.Entity.OrganizationId = (int)orgId;
        }

        private void ApplyAudit()
        {
            var entries = ChangeTracker.Entries()
                .Where(e =>
                    e.State == EntityState.Added ||
                    e.State == EntityState.Modified ||
                    e.State == EntityState.Deleted);

            ApplyOrganizationScope();

            var user = _currentContextProvider.GetUserIdentity();
            if (user == null) return;

            foreach (var entry in entries)
            {
                // Not every entity has the audit columns (e.g. the authorization tables).
                if (entry.Metadata.FindProperty(DatabaseConstants.ModifiedBy) is not null)
                    entry.Property(DatabaseConstants.ModifiedBy).CurrentValue = user.Id;
                if (entry.Metadata.FindProperty(DatabaseConstants.ModifiedAt) is not null)
                    entry.Property(DatabaseConstants.ModifiedAt).CurrentValue = DateTimeOffset.UtcNow;
            }
        }

        #region Authorization DbSets

        public DbSet<ProductUserAuthorization> ProductUserAuthorizations => Set<ProductUserAuthorization>();
        public DbSet<ProductUserRole> ProductUserRoles => Set<ProductUserRole>();
        public DbSet<ProductUserPermission> ProductUserPermissions => Set<ProductUserPermission>();

        #endregion
    }
}
