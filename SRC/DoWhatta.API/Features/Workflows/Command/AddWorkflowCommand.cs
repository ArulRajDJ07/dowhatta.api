    using DoWhatta.Platform.Data.Mediator.BaseCommands;
    using DoWhatta.Platform.DTO.Features.Workflows.Models;

    namespace DoWhatta.API.Features.Workflows.Command
    {
        public record AddWorkflowCommand(AddWorkflowRequest workflowRequest)
            : BaseAddCommand<AddWorkflowRequest, WorkflowResponse>(workflowRequest);
        
        public record UpdateWorkflowCommand(AddWorkflowRequest workflowRequest)
            : BaseUpdateCommand<AddWorkflowRequest, WorkflowResponse>(workflowRequest);
    }