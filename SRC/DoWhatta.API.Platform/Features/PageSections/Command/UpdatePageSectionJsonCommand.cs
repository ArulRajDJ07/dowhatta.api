using DoWhatta.Platform.Data.Mediator.BaseCommands;
using DoWhatta.Platform.DTO.Common;
using DoWhatta.Platform.DTO.Features.PageSections.Models;

namespace DoWhatta.API.Features.PageSections.Command
{
    public record UpdatePageSectionWorkflowJsonCommand(UpdateWorkflowJsonRequest Request)
        : BaseUpdateCommand<UpdateWorkflowJsonRequest, PageSectionResponse>(Request);

    public record UpdatePageSectionSaveConfigJsonCommand(UpdateSaveConfigJsonRequest Request)
        : BaseUpdateCommand<UpdateSaveConfigJsonRequest, PageSectionResponse>(Request);
}
