using DoWhatta.Platform.Data.Marker;
using DoWhatta.Platform.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DoWhatta.API.Product.Data.Konnet.Configuration
{
    public class BookingConfig : IEntityTypeConfiguration<Booking>, IProductDbContextMarker
    {
        public void Configure(EntityTypeBuilder<Booking> builder)
        {
            builder.ToTable("Booking");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.OrganizationId).IsRequired();
            builder.HasIndex(x => x.OrganizationId);
            builder.HasIndex(x => new { x.OrganizationId, x.BrandId });
            builder.HasIndex(x => new { x.OrganizationId, x.ApartmentId });
            builder.HasIndex(x => new { x.OrganizationId, x.EventId });
            // One live booking per apartment, date and slot. Cancelled bookings free the slot, as the 409 check in BookingController does.
            builder.HasIndex(x => new { x.OrganizationId, x.ApartmentId, x.BookingDate, x.TimeSlot })
                .IsUnique()
                .HasFilter("[Status] <> 'Cancelled'")
                .HasDatabaseName("UX_Booking_LiveSlot");
            builder.Property(x => x.BrandId).IsRequired();
            builder.Property(x => x.ApartmentId).IsRequired();
            builder.Property(x => x.EventId).IsRequired();
            builder.Property(x => x.BookingDate).IsRequired();
            builder.Property(x => x.TimeSlot).IsRequired().HasMaxLength(50);
            builder.Property(x => x.Amount).IsRequired().HasPrecision(18, 2);
            builder.Property(x => x.CampaignNotes).HasMaxLength(1000);
            builder.Property(x => x.Status).IsRequired().HasMaxLength(50);
            builder.Property(x => x.CancellationCharge).IsRequired().HasPrecision(18, 2).HasDefaultValue(0m);
        }
    }
}
