using DoWhatta.Platform.Entities;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using DoWhatta.Platform.Data.Marker;

namespace DoWhatta.API.Data.Configuration
{
    public class PageFieldConfig : IEntityTypeConfiguration<PageField>, IPlatformDbContextMarker
    {
        public void Configure(EntityTypeBuilder<PageField> builder)
        {
            builder.ToTable("PageField");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.PageSectionId);
            builder.Property(x => x.FieldName);
            builder.Property(x => x.FieldType)
                   .HasConversion<int>()   
                   .IsRequired();
            builder.Property(x => x.Placeholder).HasMaxLength(LengthConstants.NameLength);
            builder.Property(x => x.EntityFieldName).HasMaxLength(LengthConstants.NameLength);
            builder.Property(x => x.Tooltip).HasMaxLength(LengthConstants.NameLength);
            builder.Property(x => x.Value).HasMaxLength(LengthConstants.NameLength);
            builder.Property(x => x.DisplayOrder);
            builder.Property(x => x.IsRequired);
            builder.Property(x => x.IsVisible);
            builder.Property(x => x.IsReadOnly);
            builder.Property(x => x.Row);
            builder.Property(x => x.Width);
            builder.Property(x => x.CssClass);
            builder.Property(x => x.Style);
            builder.Property(x => x.OptionsJson);
            builder.Property(x => x.ValidationRulesJson).HasMaxLength(LengthConstants.DataMaxLength);
            builder.Property(x => x.RenderConditionExpression).HasMaxLength(LengthConstants.DataMaxLength);
            builder.Property(x => x.IsActive).HasMaxLength(LengthConstants.NameLength);

            // Relationship configuration for PageSection (No Action on Delete)

            builder.HasOne(x => x.Section).WithMany().OnDelete(DeleteBehavior.NoAction);
        }
    }
}
