using DoWhatta.Platform.Data.Marker;
using DoWhatta.Platform.Entities.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DoWhatta.API.Product.Data.Configuration
{
    public class ProductUserPermissionConfiguration : IEntityTypeConfiguration<ProductUserPermission>, IProductDbContextMarker
    {
        public void Configure(EntityTypeBuilder<ProductUserPermission> builder)
        {
            #region Table

            builder.ToTable("ProductUserPermission");

            #endregion

            #region Key

            builder.HasKey(x => x.Id);

            #endregion

            #region Properties

            builder.Property(x => x.PermissionCode).IsRequired().HasMaxLength(200);
            builder.Property(x => x.IsGranted).IsRequired();

            #endregion

            #region Relationships

            builder.HasOne(x => x.ProductUserAuthorization)
                .WithMany()
                .HasForeignKey(x => x.ProductUserAuthorizationId)
                .OnDelete(DeleteBehavior.Cascade);

            #endregion

            #region Indexes

            builder.HasIndex(x => new { x.ProductUserAuthorizationId, x.PermissionCode })
                .IsUnique()
                .HasDatabaseName("UX_ProductUserPermission_UserPermission");

            #endregion
        }
    }
}
