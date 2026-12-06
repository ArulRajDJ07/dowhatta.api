using DoWhatta.Platform.Data.Marker;
using DoWhatta.Platform.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DoWhatta.API.Data.Configuration
{
    public class ProductConfig : IEntityTypeConfiguration<Product>, IPlatformDbContextMarker
    {
        public void Configure(EntityTypeBuilder<Product> builder)
        {
            builder.ToTable("Product");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.ProductTemplateID);
            builder.Property(x => x.OrganizationID);
            builder.Property(x => x.Name).HasMaxLength(LengthConstants.NameLength);
            builder.Property(x => x.ProductType)
                  .HasConversion<int>()
                  .IsRequired();
            builder.Property(x => x.Code).HasMaxLength(LengthConstants.StandardTextLength);
            builder.Property(x => x.ShortCode).HasMaxLength(10);
            builder.Property(x => x.LandingRoute).HasMaxLength(LengthConstants.StandardTextLength);
            builder.Property(x => x.WorkflowJson);
            builder.Property(x => x.Version).HasMaxLength(LengthConstants.StandardTextLength); 
            builder.Property(x => x.status);
            builder.Property(x => x.ModifiedBy);

            // Relationship configuration for Product to ProductFeature
            builder.HasMany(x => x.ProductFeature)
                .WithOne(x => x.Product)
                .HasForeignKey(x => x.ProductId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
