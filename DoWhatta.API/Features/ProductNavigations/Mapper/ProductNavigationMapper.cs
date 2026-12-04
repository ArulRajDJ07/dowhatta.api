    using AutoMapper;
    using DoWhatta.Platform.DTO.Features.ProductNavigations.Models;
    using DoWhatta.Platform.Entities;

    namespace DoWhatta.API.Features.ProductNavigations.Mapper
    {
        public class ProductNavigationMapper : Profile
        {
            public ProductNavigationMapper()
            {
                CreateMap<AddProductNavigationRequest, ProductNavigation>();
                CreateMap<ProductNavigation, ProductNavigationResponse>();
            }
        }
    }