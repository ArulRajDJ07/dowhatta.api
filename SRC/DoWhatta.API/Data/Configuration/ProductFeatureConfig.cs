using DoWhatta.Platform.Data.Marker;
using DoWhatta.Platform.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DoWhatta.API.Data.Configuration
{
    public class ProductFeatureConfig : IEntityTypeConfiguration<ProductFeature>, IPlatformDbContextMarker
    {
        public void Configure(EntityTypeBuilder<ProductFeature> builder)
        {
            builder.ToTable("ProductFeature");
            builder.HasKey(x => x.Id);            
            builder.Property(x => x.ProductId);
            builder.Property(x => x.FeatureName).HasMaxLength(LengthConstants.NameLength);
            builder.Property(x => x.FeatureCode).HasMaxLength(LengthConstants.NameLength);
            builder.Property(x => x.FeatureMenu).HasMaxLength(LengthConstants.NameLength);
            builder.Property(x => x.Description).HasMaxLength(LengthConstants.DescriptionLength);
            builder.Property(x => x.FeatureType);
            builder.Property(x => x.DefaultValue).HasMaxLength(LengthConstants.StandardTextLength);
            builder.Property(x => x.DefaultRoute).HasMaxLength(LengthConstants.StandardTextLength);
            builder.Property(x => x.DefaultPageId);
            builder.Property(x => x.IsCustomizable);
            builder.Property(x => x.WorkflowJson);
            builder.Property(x => x.HasFeatureMenu);
            builder.Property(x => x.FeatureOrder);
            builder.Property(x => x.IsActive);
            builder.Property(x => x.CreatedAt);
            builder.Property(x => x.ModifiedAt);
            builder.Property(x => x.ModifiedBy);
            
            // Relationship configuration for ProductFeature to Product
            builder.HasOne(x => x.Product)
                .WithMany(x => x.ProductFeature)
                .HasForeignKey(x => x.ProductId)
                .OnDelete(DeleteBehavior.Cascade);

            // Relationship configuration for ProductFeature to FeaturePage
            builder.HasMany(x => x.Pages)
                .WithOne(x => x.Feature)
                .HasForeignKey(x => x.ProductFeatureId)
                .OnDelete(DeleteBehavior.Cascade);

        }
    }
}
