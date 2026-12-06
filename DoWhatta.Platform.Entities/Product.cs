namespace DoWhatta.Platform.Entities
{
    public class Product : BaseEntity, ISoftDeletable
    {
        public bool IsDeleted { get; set; }

        public int ProductTemplateID { get; set; }
        public int OrganizationID { get; set; }
        public string Name { get; set; } = default!;
        public ProductType ProductType { get; set; }
        public string Code { get;set; } = default!;
        /// <summary>Short product code (max 10), e.g. "KNT". Optional; carried into the published snapshot and the runtime context.</summary>
        public string? ShortCode { get; set; }
        public string Version { get; set; } = default!;
        /// <summary>Route the runtime opens first (e.g. "onboarding/role"). Optional; carried into the published snapshot.</summary>
        public string? LandingRoute { get; set; }
        public string? WorkflowJson { get; set; }
        public bool status { get;set; }
        public ICollection<ProductFeature> ProductFeature { get; set; }

    }

    public enum ProductType
    {
        Mobile,
        Web,
        Hybrid
    }
}
