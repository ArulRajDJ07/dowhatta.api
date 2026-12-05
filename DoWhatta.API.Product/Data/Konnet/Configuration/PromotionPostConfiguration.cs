using DoWhatta.Platform.Data.Marker;
using DoWhatta.Platform.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DoWhatta.API.Product.Data.Konnet.Configuration
{
    public class PromotionPostConfig : IEntityTypeConfiguration<PromotionPost>, IProductDbContextMarker
    {
        public void Configure(EntityTypeBuilder<PromotionPost> builder)
        {
            builder.ToTable("PromotionPost");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.OrganizationId).IsRequired();
            builder.HasIndex(x => x.OrganizationId);
            builder.HasIndex(x => new { x.OrganizationId, x.BrandId });
            builder.Property(x => x.BrandId).IsRequired();
            builder.Property(x => x.Title).IsRequired().HasMaxLength(256);
            builder.Property(x => x.Description).IsRequired().HasMaxLength(1000);
            builder.Property(x => x.TargetLocation).HasMaxLength(256);
            builder.Property(x => x.VenueTypes).HasMaxLength(200);
            builder.Property(x => x.BudgetMin).HasPrecision(18, 2);
            builder.Property(x => x.BudgetMax).HasPrecision(18, 2);
            builder.Property(x => x.OfferToApartment).HasMaxLength(1000);
            builder.Property(x => x.StartDate);
            builder.Property(x => x.EndDate);
            builder.Property(x => x.Status).IsRequired().HasMaxLength(50);
        }
    }
}
