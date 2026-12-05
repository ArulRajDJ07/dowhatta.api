using DoWhatta.Platform.Data.Marker;
using DoWhatta.Platform.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DoWhatta.API.Product.Data.Konnet.Configuration
{
    public class ApartmentAvailabilityConfig : IEntityTypeConfiguration<ApartmentAvailability>, IProductDbContextMarker
    {
        public void Configure(EntityTypeBuilder<ApartmentAvailability> builder)
        {
            builder.ToTable("ApartmentAvailability");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.OrganizationId).IsRequired();
            builder.HasIndex(x => x.OrganizationId);
            builder.HasIndex(x => new { x.OrganizationId, x.ApartmentId });
            builder.Property(x => x.ApartmentId).IsRequired();
            builder.Property(x => x.IsListingEnabled).IsRequired();
            builder.Property(x => x.EnableEntireWeek).IsRequired();
            builder.Property(x => x.AvailableDays).HasMaxLength(100);
            builder.Property(x => x.StartTime);
            builder.Property(x => x.EndTime);
            builder.Property(x => x.EnableForMonth).IsRequired();
            builder.Property(x => x.ValidFrom);
            builder.Property(x => x.ValidTo);
            builder.Property(x => x.IsSuspended).IsRequired();
        }
    }
}
