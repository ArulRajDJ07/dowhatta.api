using DoWhatta.Platform.Data.Marker;
using DoWhatta.Platform.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DoWhatta.API.Product.Data.Konnet.Configuration
{
    public class BrandConfig : IEntityTypeConfiguration<Brand>, IProductDbContextMarker
    {
        public void Configure(EntityTypeBuilder<Brand> builder)
        {
            builder.ToTable("Brand");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.OrganizationId).IsRequired();
            builder.HasIndex(x => x.OrganizationId);

            builder.Property(x => x.BrandName).IsRequired().HasMaxLength(256);
            builder.Property(x => x.Industry).IsRequired().HasMaxLength(100);
            builder.Property(x => x.Website).HasMaxLength(256);
            builder.Property(x => x.ContactName).IsRequired().HasMaxLength(256);
            builder.Property(x => x.Email).IsRequired().HasMaxLength(256);
            builder.Property(x => x.Phone).IsRequired().HasMaxLength(20);
            builder.Property(x => x.Status).HasMaxLength(50);
        }
    }
}
