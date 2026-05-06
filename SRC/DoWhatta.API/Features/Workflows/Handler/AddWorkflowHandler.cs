    using AutoMapper;
    using DoWhatta.Platform.Data.Mediator.Handlers;
    using DoWhatta.Platform.DTO.Features.Workflows.Models;
    using DoWhatta.Platform.Entities;
    using DoWhatta.API.Repositories.Interface;
    using DoWhatta.API.Features.Workflows.Command;

    namespace DoWhatta.API.Features.Workflows.Handler
    {
        public class AddWorkflowHandler(IMapper mapper, IWorkflowRepository workflowRepository)
            : BaseAddHandler<AddWorkflowCommand, AddWorkflowRequest, Workflow, IWorkflowRepository, WorkflowResponse>(mapper, workflowRepository);
        
        public class UpdateWorkflowHandler(IMapper mapper, IWorkflowRepository workflowRepository)
            : BaseUpdateHandler<UpdateWorkflowCommand, AddWorkflowRequest, Workflow, IWorkflowRepository, WorkflowResponse>(mapper, workflowRepository);
    }