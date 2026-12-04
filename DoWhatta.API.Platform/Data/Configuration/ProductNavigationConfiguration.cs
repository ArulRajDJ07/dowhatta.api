   using DoWhatta.Platform.Entities;
   using DoWhatta.Platform.Data.Marker;
   using Microsoft.EntityFrameworkCore;
   using Microsoft.EntityFrameworkCore.Metadata.Builders;

   namespace DoWhatta.API.Data.Configuration
   {
       public class ProductNavigationConfig : IEntityTypeConfiguration<ProductNavigation> , IPlatformDbContextMarker
    {
        public void Configure(EntityTypeBuilder<ProductNavigation> builder)
        {
            builder.ToTable("ProductNavigation");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.Id);

            builder.Property(x => x.ProductId);
            builder.Property(x => x.ProductFeatureId);
            builder.Property(x => x.FeaturePageId);
            builder.Property(x => x.PageSectionId);

            builder.Property(x => x.Platform);

            builder.Property(x => x.ParentId);

            builder.Property(x => x.NavigationType);

            builder.Property(x => x.NavigationGroup);

            builder.Property(x => x.Name);

            builder.Property(x => x.Icon);

            builder.Property(x => x.Route);

            builder.Property(x => x.DisplayOrder);

            builder.Property(x => x.IsVisible);

            builder.Property(x => x.IsActive);


        }
       }
   }