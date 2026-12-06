using DoWhatta.Platform.Data.Marker;
using DoWhatta.Platform.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DoWhatta.API.Product.Data.Konnet.Configuration
{
    public class OrganizationSnapshotPinConfiguration : IEntityTypeConfiguration<OrganizationSnapshotPin>, IProductDbContextMarker
    {
        public void Configure(EntityTypeBuilder<OrganizationSnapshotPin> builder)
        {
            builder.ToTable("OrganizationSnapshotPin");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.OrganizationId).IsRequired();
            builder.Property(x => x.ProductId).IsRequired();
            builder.Property(x => x.SnapshotId).IsRequired();

            // One pin per organization and product.
            builder.HasIndex(x => new { x.OrganizationId, x.ProductId }).IsUnique();
            builder.HasIndex(x => x.SnapshotId);
        }
    }
}
