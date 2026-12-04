using AutoMapper;
using DoWhatta.Platform.DTO.Features.FeaturePage;
using DoWhatta.Platform.DTO.Features.FeaturePage.Models;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Features.FeaturePages.Mapper
{
    public class FeaturePageMapper : Profile
    {
        public FeaturePageMapper()
        {
            CreateMap<AddFeaturePageRequest, FeaturePage>();
            CreateMap<FeaturePage, FeaturePageResponse>();
        }
    }
}