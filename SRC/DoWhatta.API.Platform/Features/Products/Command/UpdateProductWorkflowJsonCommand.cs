using DoWhatta.Platform.Data.Mediator.BaseCommands;
using DoWhatta.Platform.DTO.Common;
using DoWhatta.Platform.DTO.Features.Products.Models;

namespace DoWhatta.API.Features.Products.Command
{
    public record UpdateProductWorkflowJsonCommand(UpdateWorkflowJsonRequest Request)
        : BaseUpdateCommand<UpdateWorkflowJsonRequest, ProductResponse>(Request);
}
