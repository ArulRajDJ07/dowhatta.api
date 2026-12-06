using System.ComponentModel.DataAnnotations;
using DoWhatta.Platform.DTO.Model;
using EntityNavigationPlatform = DoWhatta.Platform.Entities.NavigationPlatform;
using EntityNavigationType = DoWhatta.Platform.Entities.NavigationType;
using EntityNavigationGroup = DoWhatta.Platform.Entities.NavigationGroup;


namespace DoWhatta.Platform.DTO.Features.ProductNavigations.Models
    {
        public class AddProductNavigationRequest : BaseModel
        {
        [Required]
        public int ProductId { get; set; }

        [Required]
        public EntityNavigationPlatform Platform { get; set; }

        
        public int? ParentId { get; set; }

        [Required]
        public EntityNavigationType NavigationType { get; set; }

        [Required]
        public EntityNavigationGroup NavigationGroup { get; set; }

        [Required]
        public string Name { get; set; }

        
        public string? Icon { get; set; }

        
        public string? Route { get; set; }

        [Required]
        public int DisplayOrder { get; set; }

        [Required]
        public bool IsVisible { get; set; }

        [Required]
        public bool IsActive { get; set; }

        
        public int? ProductFeatureId { get; set; }

        /// <summary>Page this menu opens (FeaturePage.Id). Null on update keeps the stored link.</summary>
        public int? FeaturePageId { get; set; }
        }



    public class NavMenu
    {
        public NavMenu()
        {
            NavMenuList = new List<NavMenuItem>();
        }
        public List<NavMenuItem> NavMenuList { get; set; }
    }
    public class NavMenuItem
    {
        public EntityNavigationType Type { get; set; }
        public string Name { get; set; }
        public string Icon { get; set; }
        public string Path { get; set; }
        public bool IsHasChild { get; set; }
        public List<SubNavMenuItem> SubCategory { get; set; }

    }

    public class SubNavMenuItem
    {
        public string Name { get; set; }
        public string Path { get; set; }
    }
  
}