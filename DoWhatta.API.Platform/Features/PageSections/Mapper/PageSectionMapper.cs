using AutoMapper;
using DoWhatta.Platform.DTO.Common;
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

            // Used by POST {id}/workflow-json and {id}/save-config-json. Without these maps both
            // endpoints failed with AutoMapper "missing type map" errors.
            CreateMap<UpdateWorkflowJsonRequest, PageSection>();
            CreateMap<UpdateSaveConfigJsonRequest, PageSection>();
        }
    }
}