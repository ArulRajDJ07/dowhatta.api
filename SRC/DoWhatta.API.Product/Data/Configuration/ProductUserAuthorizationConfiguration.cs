using DoWhatta.Platform.Data.Marker;
using DoWhatta.Platform.Entities.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DoWhatta.API.Product.Data.Configuration
{
    public class ProductUserAuthorizationConfiguration : IEntityTypeConfiguration<ProductUserAuthorization>, IProductDbContextMarker
    {
        public void Configure(EntityTypeBuilder<ProductUserAuthorization> builder)
        {
            #region Table

            builder.ToTable("ProductUserAuthorization");

            #endregion

            #region Key

            builder.HasKey(x => x.Id);

            #endregion

            #region Properties

            builder.Property(x => x.PlatformUserId).IsRequired().HasMaxLength(200);
            builder.Property(x => x.OrganizationId).IsRequired();
            builder.Property(x => x.ProductId).IsRequired();
            builder.Property(x => x.IsActive).IsRequired();

            #endregion

            #region Indexes

            builder.HasIndex(x => new { x.PlatformUserId, x.OrganizationId, x.ProductId })
                .IsUnique()
                .HasDatabaseName("UX_ProductUserAuthorization_UserOrgProduct");

            #endregion
        }
    }
}
