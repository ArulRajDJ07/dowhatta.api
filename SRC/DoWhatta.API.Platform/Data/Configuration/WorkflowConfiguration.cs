   using DoWhatta.Platform.Entities;
   using DoWhatta.Platform.Data.Marker;
   using Microsoft.EntityFrameworkCore;
   using Microsoft.EntityFrameworkCore.Metadata.Builders;

   namespace DoWhatta.API.Data.Configuration
   {
       public class WorkflowConfig : IEntityTypeConfiguration<Workflow> , IPlatformDbContextMarker
       {
           public void Configure(EntityTypeBuilder<Workflow> builder)
           {
   builder.ToTable("Workflow");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name);

        builder.Property(x => x.Status);

        builder.Property(x => x.Step);
           }
       }
   }