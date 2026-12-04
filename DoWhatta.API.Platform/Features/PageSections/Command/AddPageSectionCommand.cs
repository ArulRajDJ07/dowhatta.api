using DoWhatta.Platform.Data.Mediator.BaseCommands;
using DoWhatta.Platform.DTO.Features.PageSections.Models;

namespace DoWhatta.API.Features.PageSections.Command
{
    public record AddPageSectionCommand(AddPageSectionRequest pageSectionRequest)
        : BaseAddCommand<AddPageSectionRequest, PageSectionResponse>(pageSectionRequest);
    
    public record UpdatePageSectionCommand(AddPageSectionRequest pageSectionRequest)
        : BaseUpdateCommand<AddPageSectionRequest, PageSectionResponse>(pageSectionRequest);
}