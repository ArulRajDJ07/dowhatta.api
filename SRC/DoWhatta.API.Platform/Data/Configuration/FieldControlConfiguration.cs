using DoWhatta.Platform.Entities;
using DoWhatta.Platform.Data.Marker;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DoWhatta.API.Data.Configuration
{
    public class FieldControlConfig
        : IEntityTypeConfiguration<FieldControl>, IPlatformDbContextMarker
    {
        public void Configure(EntityTypeBuilder<FieldControl> builder)
        {
            // 👇 THIS IS CRITICAL
            builder.ToTable("FieldControl");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.Name).IsRequired();
            builder.Property(x => x.Icon);
            builder.Property(x => x.Type);
            builder.Property(x => x.status);

            // optional audit fields if present
            builder.Property(x => x.CreatedAt);
            builder.Property(x => x.ModifiedAt);
            builder.Property(x => x.ModifiedBy);
        }
    }
}
