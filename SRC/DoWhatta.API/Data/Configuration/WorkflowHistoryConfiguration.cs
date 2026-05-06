   using DoWhatta.Platform.Entities;
   using DoWhatta.Platform.Data.Marker;
   using Microsoft.EntityFrameworkCore;
   using Microsoft.EntityFrameworkCore.Metadata.Builders;

   namespace DoWhatta.API.Data.Configuration
   {
       public class WorkflowHistoryConfig : IEntityTypeConfiguration<WorkflowHistory> , IPlatformDbContextMarker
       {
           public void Configure(EntityTypeBuilder<WorkflowHistory> builder)
           {
   builder.ToTable("WorkflowHistory");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Version);

        builder.Property(x => x.Modified);
           }
       }
   }