using DoWhatta.Platform.Data.Marker;
using DoWhatta.Platform.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DoWhatta.API.Product.Data.Konnet.Configuration
{
    public class FieldPartnerLocationConfig : IEntityTypeConfiguration<FieldPartnerLocation>, IProductDbContextMarker
    {
        public void Configure(EntityTypeBuilder<FieldPartnerLocation> builder)
        {
            builder.ToTable("FieldPartnerLocation");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.OrganizationId).IsRequired();
            builder.Property(x => x.FieldPartnerId).IsRequired();
            builder.HasIndex(x => new { x.OrganizationId, x.FieldPartnerId }).IsUnique();
            builder.Property(x => x.ConsentedAt).IsRequired();
            builder.Property(x => x.Latitude).HasPrecision(9, 6);
            builder.Property(x => x.Longitude).HasPrecision(9, 6);
            builder.Property(x => x.AccuracyMeters).HasPrecision(8, 1);
        }
    }
}
