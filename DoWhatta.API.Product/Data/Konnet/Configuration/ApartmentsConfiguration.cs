using DoWhatta.Platform.Data.Marker;
using DoWhatta.Platform.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DoWhatta.API.Product.Data.Konnet.Configuration
   {
       public class ApartmentsConfig : IEntityTypeConfiguration<Apartments>,IProductDbContextMarker
    {
           public void Configure(EntityTypeBuilder<Apartments> builder)
           {
       builder.ToTable("Apartments");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.OrganizationId).IsRequired();
        builder.HasIndex(x => x.OrganizationId);

        builder.Property(x => x.ApartmentName);

        builder.Property(x => x.Address);

        builder.Property(x => x.City);

        builder.Property(x => x.Pincode);

        builder.Property(x => x.ContactPerson);

        builder.Property(x => x.ContactNumber);

        builder.Property(x => x.Email);

        builder.Property(x => x.SupportedEventTypes);

        builder.Property(x => x.AllowedPromotions);

        builder.Property(x => x.AvailableAmenities);

        builder.Property(x => x.IsBookingAdvanceRequired);

        builder.Property(x => x.BookingCharges);
        builder.Property(x => x.Latitude).HasPrecision(9, 6);
        builder.Property(x => x.Longitude).HasPrecision(9, 6);

        builder.Property(x => x.BookingWindowDays);

        builder.Property(x => x.NoiseRestrictionTime);

        builder.Property(x => x.MaxVisitorsAllowed);

        builder.Property(x => x.SecurityProtocols);

            builder.Property(x => x.FieldPartnerID);
            builder.Property(x => x.ApprovalStatus).HasMaxLength(20);

            builder.Property(x => x.State).HasMaxLength(100);

            builder.Property(x => x.TotalHouseholds);

            builder.Property(x => x.Photos).HasMaxLength(2000);
        }
       }
   }