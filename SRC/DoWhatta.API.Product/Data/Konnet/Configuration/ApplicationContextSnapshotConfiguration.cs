using DoWhatta.Platform.Data.Marker;
using DoWhatta.Platform.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DoWhatta.API.Product.Data.Konnet.Configuration
{
    public class ApplicationContextSnapshotConfiguration : IEntityTypeConfiguration<ApplicationContextSnapshot>, IProductDbContextMarker
    {
        public void Configure(EntityTypeBuilder<ApplicationContextSnapshot> builder)
        {
            builder.ToTable("ApplicationContextSnapshot");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.ProductId).IsRequired();
            builder.Property(x => x.Version).IsRequired();
            builder.Property(x => x.IsActive).IsRequired();
            builder.Property(x => x.PublishedAt).IsRequired();

            builder.Property(x => x.PayloadJson)
                .IsRequired();

            builder.HasIndex(x => new { x.ProductId, x.Version }).IsUnique();
            builder.HasIndex(x => new { x.ProductId, x.IsActive });
        }
    }
}
