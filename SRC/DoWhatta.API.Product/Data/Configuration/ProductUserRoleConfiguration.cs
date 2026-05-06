using DoWhatta.Platform.Data.Marker;
using DoWhatta.Platform.Entities.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DoWhatta.API.Product.Data.Configuration
{
    public class ProductUserRoleConfiguration : IEntityTypeConfiguration<ProductUserRole>, IProductDbContextMarker
    {
        public void Configure(EntityTypeBuilder<ProductUserRole> builder)
        {
            #region Table

            builder.ToTable("ProductUserRole");

            #endregion

            #region Key

            builder.HasKey(x => x.Id);

            #endregion

            #region Properties

            builder.Property(x => x.RoleCode).IsRequired().HasMaxLength(100);

            #endregion

            #region Relationships

            builder.HasOne(x => x.ProductUserAuthorization)
                .WithMany()
                .HasForeignKey(x => x.ProductUserAuthorizationId)
                .OnDelete(DeleteBehavior.Cascade);

            #endregion

            #region Indexes

            builder.HasIndex(x => new { x.ProductUserAuthorizationId, x.RoleCode })
                .IsUnique()
                .HasDatabaseName("UX_ProductUserRole_UserRole");

            #endregion
        }
    }
}
