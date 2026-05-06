    using DoWhatta.Platform.Data.Mediator.BaseCommands;
    using DoWhatta.Platform.DTO.Features.WorkflowSteps.Models;

    namespace DoWhatta.API.Features.WorkflowSteps.Command
    {
        public record AddWorkflowStepCommand(AddWorkflowStepRequest workflowStepRequest)
            : BaseAddCommand<AddWorkflowStepRequest, WorkflowStepResponse>(workflowStepRequest);
    }