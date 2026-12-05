using DoWhatta.Platform.Data.Marker;
using DoWhatta.Platform.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DoWhatta.API.Product.Data.Konnet.Configuration
{
    public class PartnerTaskConfig : IEntityTypeConfiguration<PartnerTask>, IProductDbContextMarker
    {
        public void Configure(EntityTypeBuilder<PartnerTask> builder)
        {
            builder.ToTable("PartnerTask");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.OrganizationId).IsRequired();
            builder.HasIndex(x => x.OrganizationId);
            builder.HasIndex(x => new { x.OrganizationId, x.FieldPartnerId });
            builder.HasIndex(x => new { x.OrganizationId, x.ApartmentId });
            builder.Property(x => x.FieldPartnerId).IsRequired();
            builder.Property(x => x.ApartmentId);
            builder.Property(x => x.Title).IsRequired().HasMaxLength(256);
            builder.Property(x => x.TaskType).IsRequired().HasMaxLength(50);
            builder.Property(x => x.Location).HasMaxLength(256);
            builder.Property(x => x.Address).HasMaxLength(500);
            builder.Property(x => x.Latitude).HasPrecision(9, 6);
            builder.Property(x => x.Longitude).HasPrecision(9, 6);
            builder.Property(x => x.ScheduledDate).IsRequired();
            builder.Property(x => x.StartTime);
            builder.Property(x => x.EndTime);
            builder.Property(x => x.Status).IsRequired().HasMaxLength(50);
            builder.Property(x => x.Notes).HasMaxLength(1000);
        }
    }
}
