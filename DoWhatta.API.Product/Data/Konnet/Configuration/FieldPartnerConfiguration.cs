using DoWhatta.Platform.Data.Marker;
using DoWhatta.Platform.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DoWhatta.API.Product.Data.Konnet.Configuration
   {
       public class FieldPartnerConfig : IEntityTypeConfiguration<FieldPartner>, IProductDbContextMarker
       {
           public void Configure(EntityTypeBuilder<FieldPartner> builder)
           {
   builder.ToTable("FieldPartner");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.OrganizationId).IsRequired();
        builder.HasIndex(x => x.OrganizationId);

        builder.Property(x => x.FullName);

        builder.Property(x => x.MobileNumber);

        builder.Property(x => x.EmailAddress);

        builder.Property(x => x.DateOfBirth);

        builder.Property(x => x.Gender);

        builder.Property(x => x.CurrentAddress);

        builder.Property(x => x.City);

        builder.Property(x => x.Pincode);

        builder.Property(x => x.VehicleType);

        builder.Property(x => x.VehicleNumber);

        builder.Property(x => x.DriversLicenseNumber);

        builder.Property(x => x.ProfilePhoto);

        builder.Property(x => x.AadharFront);

        builder.Property(x => x.AadharBack);

        builder.Property(x => x.DrivingLicense);

        builder.Property(x => x.PanCard).HasMaxLength(500);

        builder.Property(x => x.ApprovalStatus).HasMaxLength(20);

        builder.Property(x => x.PartnerType).HasMaxLength(20);

        builder.Property(x => x.RCBook);

        builder.Property(x => x.AccountHolderName);

        builder.Property(x => x.BankName);

        builder.Property(x => x.AccountNumber);

        builder.Property(x => x.IFSCCode);

        builder.Property(x => x.EmergencyContactNumber);
           }
       }
   }