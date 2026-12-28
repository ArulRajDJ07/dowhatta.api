using DoWhatta.Platform.Data.Marker;
using DoWhatta.Platform.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DoWhatta.API.Product.Data.Konnet.Configuration
{
    public class ApartmentChangeConfig : IEntityTypeConfiguration<ApartmentChange>, IProductDbContextMarker
    {
        public void Configure(EntityTypeBuilder<ApartmentChange> builder)
        {
            builder.ToTable("ApartmentChange");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.OrganizationId).IsRequired();
            builder.Property(x => x.ApartmentName).IsRequired().HasMaxLength(200);
            builder.Property(x => x.Kind).IsRequired().HasMaxLength(20);
            builder.Property(x => x.ChangedByMobile).HasMaxLength(10);
            builder.Property(x => x.ChangedByName).HasMaxLength(200);
            builder.Property(x => x.ChangedByRole).IsRequired().HasMaxLength(30);
            builder.Property(x => x.FieldsJson).IsRequired();
            builder.Property(x => x.ReviewedByMobile).HasMaxLength(10);
            builder.HasIndex(x => new { x.OrganizationId, x.ReviewedAt, x.ChangedAt });
            builder.HasIndex(x => x.ApartmentId);
        }
    }
}
