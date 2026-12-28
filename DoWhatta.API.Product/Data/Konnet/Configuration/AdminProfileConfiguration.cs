using DoWhatta.Platform.Data.Marker;
using DoWhatta.Platform.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DoWhatta.API.Product.Data.Konnet.Configuration
{
    public class AdminProfileConfig : IEntityTypeConfiguration<AdminProfile>, IProductDbContextMarker
    {
        public void Configure(EntityTypeBuilder<AdminProfile> builder)
        {
            builder.ToTable("AdminProfile");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.OrganizationId).IsRequired();
            builder.Property(x => x.MobileKey).IsRequired().HasMaxLength(10);
            builder.HasIndex(x => new { x.OrganizationId, x.MobileKey }).IsUnique();
            builder.Property(x => x.ProfilePhoto).HasMaxLength(500);
            builder.Property(x => x.DisplayName).HasMaxLength(100);
        }
    }
}
