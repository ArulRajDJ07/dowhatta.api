using DoWhatta.Platform.Data.Marker;
using DoWhatta.Platform.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DoWhatta.API.Product.Data.Konnet.Configuration
   {
       public class EntityMasterConfig : IEntityTypeConfiguration<EntityMaster> , IProductDbContextMarker
       {
           public void Configure(EntityTypeBuilder<EntityMaster> builder)
           {
   builder.ToTable("EntityMaster");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id);

        builder.Property(x => x.ProductId);

        builder.Property(x => x.EntityName);

        builder.Property(x => x.Description);

        builder.Property(x => x.Status);
           }
       }
   }