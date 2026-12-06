    using System.Collections.Generic;
    using System.ComponentModel.DataAnnotations;
    using DoWhatta.Platform.Entities;

    namespace DoWhatta.Platform.Entities
    {
        public class ProductNavigation : BaseEntity, ISoftDeletable
        {
            public bool IsDeleted { get; set; }


        [Required]
        public int ProductId { get; set; }

        [Required]
        public NavigationPlatform Platform { get; set; }

        
        public int? ParentId { get; set; }

        [Required]
        public NavigationType NavigationType { get; set; }

        [Required]
        public NavigationGroup NavigationGroup { get; set; }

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
        public int? FeaturePageId { get; set; }
        public int? PageSectionId { get; set; }
    }

    public enum NavigationType
    {
        Category = 1,
        Menu = 2
    }

    public enum NavigationGroup
    {
        System = 1,
        Application = 2
    }

    public enum NavigationPlatform
    {
        Studio = 1,
        Portal = 2,
        Mobile = 3
    }

}