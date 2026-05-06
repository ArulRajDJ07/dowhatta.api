   using DoWhatta.Platform.Entities;
   using DoWhatta.Platform.Data.Marker;
   using Microsoft.EntityFrameworkCore;
   using Microsoft.EntityFrameworkCore.Metadata.Builders;

   namespace DoWhatta.API.Data.Configuration
   {
       public class WorkflowStepConfig : IEntityTypeConfiguration<WorkflowStep> , IPlatformDbContextMarker
       {
           public void Configure(EntityTypeBuilder<WorkflowStep> builder)
           {
   builder.ToTable("WorkflowSteps");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name);

        builder.Property(x => x.CurrentStep);

        builder.Property(x => x.PreviousStep);

        builder.Property(x => x.NextStep);

        builder.Property(x => x.Expression);

        builder.Property(x => x.Action);

        builder.Property(x => x.IfThen);

        builder.Property(x => x.Else);

        builder.Property(x => x.Status);
           }
       }
   }