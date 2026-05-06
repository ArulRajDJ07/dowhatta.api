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
            CreateMap<AddProductFeatureRequest, ProductFeature>();
            CreateMap<ProductFeature, ProductFeatureResponse>();
            CreateMap<UpdateWorkflowJsonRequest, ProductFeature>();
        }
    }
}
