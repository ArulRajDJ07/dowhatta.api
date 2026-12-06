using AutoMapper;
using DoWhatta.Platform.DTO.Common;
using DoWhatta.Platform.DTO.Features.ProductFeatures.Models;
using DoWhatta.Platform.DTO.Features.Products.Models;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Features.Products.Mapper
{
    public class ProductMapper : Profile
    {
        public ProductMapper()
        {
            CreateMap<AddProductRequest, Product>()
                .ForMember(d => d.LandingRoute, o => o.Condition(s => s.LandingRoute != null));
            CreateMap<Product, ProductResponse>();
            CreateMap<UpdateWorkflowJsonRequest, Product>();
        }
    }
}