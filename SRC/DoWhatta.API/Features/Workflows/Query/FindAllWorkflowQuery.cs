    using DoWhatta.Platform.Data.Mediator.Queries;
    using DoWhatta.Platform.DTO.Features.Workflows.Models;

    namespace DoWhatta.API.Features.Workflows.Query
    {
        public record FindAllWorkflowQuery : BaseFindAllQuery<WorkflowResponse>;
    }