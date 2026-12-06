using DoWhatta.Platform.Data.Marker;
using DoWhatta.Platform.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DoWhatta.API.Data.Configuration
{
    public class ProductRoleConfiguration : IEntityTypeConfiguration<ProductRole>, IPlatformDbContextMarker
    {
        public void Configure(EntityTypeBuilder<ProductRole> builder)
        {
            builder.ToTable("ProductRole");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.ProductId).IsRequired();
            builder.Property(x => x.RoleKey).IsRequired().HasMaxLength(100);
            builder.Property(x => x.Name).IsRequired().HasMaxLength(200);
            builder.Property(x => x.Description).HasMaxLength(1000);

            // One live role per key and product; a deleted role frees its key.
            builder.HasIndex(x => new { x.ProductId, x.RoleKey })
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");
        }
    }

    public class ProductRoleAccessConfiguration : IEntityTypeConfiguration<ProductRoleAccess>, IPlatformDbContextMarker
    {
        public void Configure(EntityTypeBuilder<ProductRoleAccess> builder)
        {
            builder.ToTable("ProductRoleAccess");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.ProductRoleId).IsRequired();
            builder.Property(x => x.ProductFeatureId).IsRequired();

            // No filter: SQL Server treats NULL page ids as equal, so a role gets one whole-feature row per feature.
            builder.HasIndex(x => new { x.ProductRoleId, x.ProductFeatureId, x.FeaturePageId }).IsUnique().HasFilter(null);
            builder.HasIndex(x => x.ProductFeatureId);
        }
    }
}
