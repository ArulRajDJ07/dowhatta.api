using AutoMapper;
using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.API.Repositories.Interface;
using DoWhatta.API.Features.PageSections.Command;
using DoWhatta.Platform.Data.Mediator.Handlers;
using DoWhatta.Platform.DTO.Common;
using DoWhatta.Platform.DTO.Features.PageSections.Models;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Features.PageSections.Handler
{
    public class UpdatePageSectionWorkflowJsonHandler(IMapper mapper, IPageSectionRepository pageSectionRepository)
        : BaseUpdateHandler<UpdatePageSectionWorkflowJsonCommand, UpdateWorkflowJsonRequest, PageSection, IPageSectionRepository, PageSectionResponse>(mapper, pageSectionRepository);

    public class UpdatePageSectionSaveConfigJsonHandler(IMapper mapper, IPageSectionRepository pageSectionRepository)
        : BaseUpdateHandler<UpdatePageSectionSaveConfigJsonCommand, UpdateSaveConfigJsonRequest, PageSection, IPageSectionRepository, PageSectionResponse>(mapper, pageSectionRepository);
}
