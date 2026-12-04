using DoWhatta.Platform.Data.Mediator.BaseCommands;
using DoWhatta.Platform.DTO.Common;
using DoWhatta.Platform.DTO.Features.ProductFeatures.Models;

namespace DoWhatta.API.Features.ProductFeatures.Command
{
    public record UpdateProductFeatureWorkflowJsonCommand(UpdateWorkflowJsonRequest Request)
        : BaseUpdateCommand<UpdateWorkflowJsonRequest, ProductFeatureResponse>(Request);
}
