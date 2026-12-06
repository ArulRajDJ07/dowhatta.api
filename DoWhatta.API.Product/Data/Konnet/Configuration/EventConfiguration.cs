using DoWhatta.Platform.Data.Marker;
using DoWhatta.Platform.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DoWhatta.API.Product.Data.Konnet.Configuration
   {
       public class EventConfig : IEntityTypeConfiguration<Event>, IProductDbContextMarker
       {
           public void Configure(EntityTypeBuilder<Event> builder)
           {
   builder.ToTable("Event");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.OrganizationId).IsRequired();
        builder.HasIndex(x => x.OrganizationId);

        builder.Property(x => x.EventName);

        builder.Property(x => x.Category);

        builder.Property(x => x.Description);
           }
       }
   }