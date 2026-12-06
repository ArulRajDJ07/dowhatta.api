    using AutoMapper;
    using DoWhatta.Platform.DTO.Features.ProductNavigations.Models;
    using DoWhatta.Platform.Entities;

    namespace DoWhatta.API.Features.ProductNavigations.Mapper
    {
        public class ProductNavigationMapper : Profile
        {
            public ProductNavigationMapper()
            {
                // FeaturePageId is new on the request: a client that does not send it keeps the stored link.
                CreateMap<AddProductNavigationRequest, ProductNavigation>()
                    .ForMember(d => d.FeaturePageId, o => o.Condition(s => s.FeaturePageId != null));
                CreateMap<ProductNavigation, ProductNavigationResponse>();
            }
        }
    }