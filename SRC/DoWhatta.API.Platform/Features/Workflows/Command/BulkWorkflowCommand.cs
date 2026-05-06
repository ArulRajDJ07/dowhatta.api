    using DoWhatta.Platform.Data.Mediator.BaseCommands;
    using DoWhatta.Platform.DTO.Features.Workflows.Models;

    namespace DoWhatta.API.Features.Workflows.Command
    {
        public record BulkAddWorkflowCommand(BulkAddWorkflowRequest workflowRequest)
            : BaseAddCommand<BulkAddWorkflowRequest, int>(workflowRequest);
    }