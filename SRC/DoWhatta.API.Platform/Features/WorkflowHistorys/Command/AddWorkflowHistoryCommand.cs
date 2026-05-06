using DoWhatta.Platform.Data.Mediator.BaseCommands;
using DoWhatta.Platform.DTO.Features.WorkflowHistorys.Models;

namespace DoWhatta.API.Features.WorkflowHistorys.Command
{
    public record AddWorkflowHistoryCommand(AddWorkflowHistoryRequest workflowHistoryRequest)
        : BaseAddCommand<AddWorkflowHistoryRequest, WorkflowHistoryResponse>(workflowHistoryRequest);
    
    public record UpdateWorkflowHistoryCommand(AddWorkflowHistoryRequest workflowHistoryRequest)
        : BaseUpdateCommand<AddWorkflowHistoryRequest, WorkflowHistoryResponse>(workflowHistoryRequest);
}