using AutoMapper;
using DoWhatta.Platform.Data.Mediator.Handlers;
using DoWhatta.Platform.DTO.Features.PageSections.Models;
using DoWhatta.Platform.Entities;
using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.API.Features.PageSections.Command;
using DoWhatta.API.Repositories.Interface;

namespace DoWhatta.API.Features.PageSections.Handler
    {
        public class AddPageSectionHandler(IMapper mapper, IPageSectionRepository pageSectionRepository)
            : BaseAddHandler<AddPageSectionCommand, AddPageSectionRequest, PageSection, IPageSectionRepository, PageSectionResponse>(mapper, pageSectionRepository);
        
        public class UpdatePageSectionHandler(IMapper mapper, IPageSectionRepository pageSectionRepository)
            : BaseUpdateHandler<UpdatePageSectionCommand, AddPageSectionRequest, PageSection, IPageSectionRepository, PageSectionResponse>(mapper, pageSectionRepository);
    }