using DoWhatta.Platform.Data.Marker;
using DoWhatta.Platform.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DoWhatta.API.Product.Data.Konnet.Configuration
   {
       public class AmenitiesConfig : IEntityTypeConfiguration<Amenities>,IProductDbContextMarker
    {
           public void Configure(EntityTypeBuilder<Amenities> builder)
           {
   builder.ToTable("Amenities");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.AmenityName);

        builder.Property(x => x.Description);
           }
       }
   }