    using DoWhatta.Platform.Data.Mediator.Queries;
    using DoWhatta.Platform.DTO.Features.WorkflowSteps.Models;

    namespace DoWhatta.API.Features.WorkflowSteps.Query
    {
        public record FindAllWorkflowStepQuery : BaseFindAllQuery<WorkflowStepResponse>;
    }