using DoWhatta.Platform.Entities;
using DoWhatta.Platform.Data.Marker;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DoWhatta.API.Product.Data.Konnet.Configuration
   {
       public class MaintenanceConfig : IEntityTypeConfiguration<Maintenance> , IProductDbContextMarker
       {
           public void Configure(EntityTypeBuilder<Maintenance> builder)
           {
   builder.ToTable("Maintenance");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name);

        builder.Property(x => x.Description);

        builder.Property(x => x.status);
           }
       }
   }