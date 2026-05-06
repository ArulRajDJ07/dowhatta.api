    using AutoMapper;
    using DoWhatta.Platform.Data.Mediator.Handlers;
    using DoWhatta.Platform.DTO.Features.WorkflowHistorys.Models;
    using DoWhatta.Platform.Entities;
    using DoWhatta.API.Repositories.Interface;
    using DoWhatta.API.Features.WorkflowHistorys.Query;

    namespace DoWhatta.API.Features.WorkflowHistorys.Handler
    {
        public class FindAllWorkflowHistoryHandler(IMapper mapper, IWorkflowHistoryRepository workflowHistoryRepository)
            : FindAllHandler<FindAllWorkflowHistoryQuery, WorkflowHistoryResponse, WorkflowHistory, IWorkflowHistoryRepository>(mapper, workflowHistoryRepository);
    }