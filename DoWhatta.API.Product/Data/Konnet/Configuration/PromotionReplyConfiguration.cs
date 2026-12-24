using DoWhatta.Platform.Data.Marker;
using DoWhatta.Platform.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DoWhatta.API.Product.Data.Konnet.Configuration
{
    public class PromotionReplyConfig : IEntityTypeConfiguration<PromotionReply>, IProductDbContextMarker
    {
        public void Configure(EntityTypeBuilder<PromotionReply> builder)
        {
            builder.ToTable("PromotionReply");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.OrganizationId).IsRequired();
            builder.HasIndex(x => x.OrganizationId);
            builder.HasIndex(x => new { x.OrganizationId, x.PromotionPostId, x.ApartmentId });
            builder.Property(x => x.PromotionPostId).IsRequired();
            builder.Property(x => x.ApartmentId).IsRequired();
            builder.Property(x => x.AuthorRole).IsRequired().HasMaxLength(50);
            builder.Property(x => x.Decision).IsRequired().HasMaxLength(50);
            builder.Property(x => x.Message).HasMaxLength(1000);
        }
    }
}
