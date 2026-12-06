
using DoWhatta.Platform.DTO.Features.ProductFeatures.Models;
using DoWhatta.Platform.DTO.Model;
namespace DoWhatta.Platform.DTO.Features.Products.Models
{
    public class ProductResponse : BaseModel
    {
       
        public int ProductTemplateID { get; set; }
        public int OrganizationID { get; set; }      
        public string Name { get; set; } = default!;
        public int ProductType { get; set; }
        public string Code { get; set; } = default!;
        public string? ShortCode { get; set; }
        public string Version { get; set; } = default!;
        public string? LandingRoute { get; set; }
        public string? WorkflowJson { get; set; }
        public bool status { get; set; }
        public List<ProductFeatureResponse> Features { get; set; }

    }
}

