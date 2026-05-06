    using DoWhatta.Platform.Data.Mediator.BaseCommands;
    using DoWhatta.Platform.DTO.Features.WorkflowHistorys.Models;

    namespace DoWhatta.API.Features.WorkflowHistorys.Command
    {
        public record BulkAddWorkflowHistoryCommand(BulkAddWorkflowHistoryRequest workflowHistoryRequest)
            : BaseAddCommand<BulkAddWorkflowHistoryRequest, int>(workflowHistoryRequest);
    }