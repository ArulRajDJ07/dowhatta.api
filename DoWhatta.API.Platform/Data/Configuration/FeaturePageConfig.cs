using DoWhatta.Platform.Entities;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using DoWhatta.Platform.Data.Marker;

namespace DoWhatta.API.Data.Configuration
{
    public class FeaturePageConfig : IEntityTypeConfiguration<FeaturePage>, IPlatformDbContextMarker
    {
        public void Configure(EntityTypeBuilder<FeaturePage> builder)
        {
            builder.ToTable("FeaturePage");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.ProductFeatureId);
            builder.Property(x => x.Slug).HasMaxLength(LengthConstants.NameLength);
            builder.Property(x => x.PageTitle).HasMaxLength(LengthConstants.NameLength);
            builder.Property(x => x.EntityName).HasMaxLength(LengthConstants.NameLength);
            builder.Property(x => x.Description).HasMaxLength(LengthConstants.DescriptionLength);
            builder.Property(x => x.DisplayOrder);
            builder.Property(x => x.IsVisible);
            builder.Property(x => x.LayoutTemplate);
            builder.Property(x => x.IsPublic);
            builder.Property(x => x.ShowInMenu);
            builder.Property(x => x.Version).HasMaxLength(LengthConstants.StandardTextLength);
            builder.Property(x => x.AccessRoles).HasMaxLength(LengthConstants.IdMaxLength);
            builder.Property(x => x.MetaTitle).HasMaxLength(LengthConstants.NameLength);
            builder.Property(x => x.MetaDescription).HasMaxLength(LengthConstants.DescriptionLength);
            builder.Property(x => x.MetaKeywords).HasMaxLength(LengthConstants.IdMaxLength);
            builder.Property(x => x.WorkflowStage).HasMaxLength(LengthConstants.IdMaxLength);
            builder.Property(x => x.WorkflowStatus).HasMaxLength(LengthConstants.IdMaxLength);
            builder.Property(x => x.WorkflowJson);
            builder.Property(x => x.SaveConfigJson); // nvarchar(max): save configs outgrew the old 1000-character cap
            builder.Property(x => x.RequiresApproval);
            builder.Property(x => x.IsEditableInStage);
            builder.Property(x => x.IsEditableInStage);
            builder.Property(x => x.ParentPageId);
            builder.Property(x => x.CreatedAt);
            builder.Property(x => x.ModifiedAt);
            builder.Property(x => x.ModifiedBy);
            builder.HasOne(t => t.Feature).WithMany(t => t.Pages).HasForeignKey(t => t.ProductFeatureId);

        
            // Relationship configuration for FeaturePage to ProductFeature
            builder.HasOne(x => x.Feature)
                .WithMany(x => x.Pages)
                .HasForeignKey(x => x.ProductFeatureId)
                .OnDelete(DeleteBehavior.Cascade);
          

            // Relationship configuration for FeaturePage to PageSection
            builder.HasMany(x => x.Sections)
                .WithOne(x => x.Page)
                .HasForeignKey(x => x.FeaturePageId)
                .OnDelete(DeleteBehavior.Cascade);

        }
    }
}
