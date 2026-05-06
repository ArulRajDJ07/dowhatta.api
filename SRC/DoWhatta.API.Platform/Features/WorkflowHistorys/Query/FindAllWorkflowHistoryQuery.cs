    using DoWhatta.Platform.Data.Mediator.Queries;
    using DoWhatta.Platform.DTO.Features.WorkflowHistorys.Models;

    namespace DoWhatta.API.Features.WorkflowHistorys.Query
    {
        public record FindAllWorkflowHistoryQuery : BaseFindAllQuery<WorkflowHistoryResponse>;
    }