using DoWhatta.Platform.Entities;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using DoWhatta.Platform.Data.Marker;

namespace DoWhatta.API.Data.Configuration
{
    public class PageSectionConfig : IEntityTypeConfiguration<PageSection>, IPlatformDbContextMarker
    {
        public void Configure(EntityTypeBuilder<PageSection> builder)
        {
            builder.ToTable("PageSection");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.FeaturePageId);
            builder.Property(x => x.PageTitle).HasMaxLength(LengthConstants.NameLength);
            builder.Property(x => x.EntityName).HasMaxLength(LengthConstants.NameLength);
            builder.Property(x => x.Description).HasMaxLength(LengthConstants.DescriptionLength);
            builder.Property(x => x.DisplayOrder);
            builder.Property(x => x.IsVisible).HasDefaultValue(true);
            builder.Property(x => x.LayoutTemplate);
            builder.Property(x => x.IsPublic).HasDefaultValue(false);
            builder.Property(x => x.IsActive).HasDefaultValue(true);
            builder.Property(x => x.WorkflowJson);
            builder.Property(x => x.SaveConfigJson); // nvarchar(max): save configs outgrew the old 1000-character cap
            builder.Property(x => x.CreatedAt);
            builder.Property(x => x.ModifiedAt);
            builder.Property(x => x.ModifiedBy);

            // Relationship configuration for FeaturePage to ProductFeature
            builder.HasOne(x => x.Page)
                .WithMany(x => x.Sections)
                .HasForeignKey(x => x.FeaturePageId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasMany(ps => ps.Fields)
                       .WithOne(f => f.Section)
                       .HasForeignKey(f => f.PageSectionId)
                       .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
