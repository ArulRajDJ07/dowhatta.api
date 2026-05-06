    using AutoMapper;
    using DoWhatta.Platform.DTO.Features.PageSections.Models;
    using DoWhatta.Platform.Entities;

    namespace DoWhatta.API.Features.PageSections.Mapper
    {
        public class PageSectionMapper : Profile
        {
            public PageSectionMapper()
            {
                CreateMap<AddPageSectionRequest, PageSection>();
                CreateMap<PageSection, PageSectionResponse>();
            }
        }
    }