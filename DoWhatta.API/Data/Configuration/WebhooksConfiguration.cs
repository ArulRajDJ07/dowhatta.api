   using DoWhatta.Platform.Entities;
using DoWhatta.Platform.Data.Marker;
   using Microsoft.EntityFrameworkCore;
   using Microsoft.EntityFrameworkCore.Metadata.Builders;

   namespace DoWhatta.API.Data.Configuration
   {
       public class WebhooksConfig : IEntityTypeConfiguration<Webhooks> , IPlatformDbContextMarker
       {
           public void Configure(EntityTypeBuilder<Webhooks> builder)
           {
   builder.ToTable("Webhooks");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id);

        builder.Property(x => x.EntityName);

        builder.Property(x => x.EventType);

        builder.Property(x => x.CallbackUrl);

        builder.Property(x => x.IsActive);
           }
       }
   }