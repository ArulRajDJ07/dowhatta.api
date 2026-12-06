using AutoMapper;
using DoWhatta.Platform.DTO.Common;
using DoWhatta.Platform.DTO.Features.ProductFeatures.Models;
using DoWhatta.Platform.DTO.Features.Products.Models;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Features.ProductFeatures.Mapper
{
    public class ProductFeatureMapper : Profile
    {
        public ProductFeatureMapper()
        {
            // FeatureCode and DefaultRoute are new on the request: a client that does not send them
            // (null) keeps the stored value instead of wiping it.
            CreateMap<AddProductFeatureRequest, ProductFeature>()
                .ForMember(d => d.FeatureCode, o => o.Condition(s => s.FeatureCode != null))
                .ForMember(d => d.DefaultRoute, o => o.Condition(s => s.DefaultRoute != null));
            CreateMap<ProductFeature, ProductFeatureResponse>();
            CreateMap<UpdateWorkflowJsonRequest, ProductFeature>();
        }
    }
}
