using DoWhatta.Platform.Data.Marker;
using DoWhatta.Platform.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DoWhatta.API.Data.Configuration
{
    public class AiDraftConfiguration : IEntityTypeConfiguration<AiDraft>, IPlatformDbContextMarker
    {
        public void Configure(EntityTypeBuilder<AiDraft> builder)
        {
            builder.ToTable("AiDraft");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.ProductId).IsRequired();
            builder.Property(x => x.Ask).IsRequired().HasMaxLength(4000);
            builder.Property(x => x.Status).IsRequired();
            builder.Property(x => x.Summary).HasMaxLength(2000);
            builder.Property(x => x.Model).HasMaxLength(LengthConstants.IdMaxLength);
            builder.Property(x => x.ValidationJson);
            builder.Property(x => x.Error).HasMaxLength(2000);
            builder.Property(x => x.ReviewNote).HasMaxLength(2000);

            builder.HasMany(x => x.Items)
                .WithOne(x => x.Draft)
                .HasForeignKey(x => x.AiDraftId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasIndex(x => new { x.ProductId, x.Status });
        }
    }

    public class AiDraftItemConfiguration : IEntityTypeConfiguration<AiDraftItem>, IPlatformDbContextMarker
    {
        public void Configure(EntityTypeBuilder<AiDraftItem> builder)
        {
            builder.ToTable("AiDraftItem");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.AiDraftId).IsRequired();
            builder.Property(x => x.Kind).IsRequired();
            builder.Property(x => x.Ref).HasMaxLength(LengthConstants.TextMaxLength);
            builder.Property(x => x.PayloadJson).IsRequired();
            builder.Property(x => x.Rationale).HasMaxLength(2000);
            builder.Property(x => x.Status).IsRequired();
            builder.Property(x => x.Error).HasMaxLength(2000);

            builder.HasIndex(x => new { x.AiDraftId, x.Sequence });
        }
    }
}
