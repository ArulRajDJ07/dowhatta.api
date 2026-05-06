using DoWhatta.Platform.Data.Mediator.BaseCommands;
using DoWhatta.Platform.DTO.Common;
using DoWhatta.Platform.DTO.Features.FeaturePage.Models;

namespace DoWhatta.API.Features.FeaturePages.Command
{
    public record UpdateFeaturePageWorkflowJsonCommand(UpdateWorkflowJsonRequest Request)
        : BaseUpdateCommand<UpdateWorkflowJsonRequest, FeaturePageResponse>(Request);

    public record UpdateFeaturePageSaveConfigJsonCommand(UpdateSaveConfigJsonRequest Request)
        : BaseUpdateCommand<UpdateSaveConfigJsonRequest, FeaturePageResponse>(Request);
}
