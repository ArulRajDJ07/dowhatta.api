using DoWhatta.Platform.DTO.Model;

// Alias entity enums explicitly
using EntityNavigationPlatform = DoWhatta.Platform.Entities.NavigationPlatform;
using EntityNavigationType = DoWhatta.Platform.Entities.NavigationType;
using EntityNavigationGroup = DoWhatta.Platform.Entities.NavigationGroup;

namespace DoWhatta.Platform.DTO.Features.ProductNavigations.Models
{
    public class ProductNavigationResponse : BaseModel
    {
        #region Identity

        public int ProductId { get; set; }

        #endregion

        #region Navigation Metadata

        public EntityNavigationPlatform Platform { get; set; }

        public int? ParentId { get; set; }

        public EntityNavigationType NavigationType { get; set; }

        public EntityNavigationGroup NavigationGroup { get; set; }

        #endregion

        #region Display

        public string Name { get; set; } = default!;

        public string? Icon { get; set; }

        public string? Route { get; set; }

        public int DisplayOrder { get; set; }

        public bool IsVisible { get; set; }

        public bool IsActive { get; set; }

        #endregion

        #region Linking

        public int? ProductFeatureId { get; set; }

        public int? FeaturePageId { get; set; }

        #endregion
    }
}
