    using AutoMapper;
    using DoWhatta.Platform.Data.Mediator.Handlers;
    using DoWhatta.Platform.DTO.Features.WorkflowHistorys.Models;
    using DoWhatta.Platform.Entities;
    using DoWhatta.API.Repositories.Interface;
    using DoWhatta.API.Features.WorkflowHistorys.Command;

    namespace DoWhatta.API.Features.WorkflowHistorys.Handler
    {
        public class AddWorkflowHistoryHandler(IMapper mapper, IWorkflowHistoryRepository workflowHistoryRepository)
            : BaseAddHandler<AddWorkflowHistoryCommand, AddWorkflowHistoryRequest, WorkflowHistory, IWorkflowHistoryRepository, WorkflowHistoryResponse>(mapper, workflowHistoryRepository);
        
        public class UpdateWorkflowHistoryHandler(IMapper mapper, IWorkflowHistoryRepository workflowHistoryRepository)
            : BaseUpdateHandler<UpdateWorkflowHistoryCommand, AddWorkflowHistoryRequest, WorkflowHistory, IWorkflowHistoryRepository, WorkflowHistoryResponse>(mapper, workflowHistoryRepository);
    }