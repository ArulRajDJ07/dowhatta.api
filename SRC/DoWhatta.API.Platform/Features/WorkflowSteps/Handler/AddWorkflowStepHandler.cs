    using AutoMapper;
    using DoWhatta.Platform.Data.Mediator.Handlers;
    using DoWhatta.Platform.DTO.Features.WorkflowSteps.Models;
    using DoWhatta.Platform.Entities;
    using DoWhatta.API.Repositories.Interface;
    using DoWhatta.API.Features.WorkflowSteps.Command;

    namespace DoWhatta.API.Features.WorkflowSteps.Handler
    {
        public class AddWorkflowStepHandler(IMapper mapper, IWorkflowStepRepository workflowStepRepository)
            : BaseAddHandler<AddWorkflowStepCommand, AddWorkflowStepRequest, WorkflowStep, IWorkflowStepRepository, WorkflowStepResponse>(mapper, workflowStepRepository);
        
        public class UpdateWorkflowStepHandler(IMapper mapper, IWorkflowStepRepository workflowStepRepository)
            : BaseUpdateHandler<UpdateWorkflowStepCommand, AddWorkflowStepRequest, WorkflowStep, IWorkflowStepRepository, WorkflowStepResponse>(mapper, workflowStepRepository);
    }