namespace DoWhatta.Platform.Entities
{
    public class Product : BaseEntity
    {
        public int ProductTemplateID { get; set; }
        public int OrganizationID { get; set; }
        public string Name { get; set; } = default!;
        public ProductType ProductType { get; set; }
        public string Code { get;set; } = default!;
        public string Version { get; set; } = default!;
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
