    using AutoMapper;
    using DoWhatta.Platform.Data.Mediator.Handlers;
    using DoWhatta.Platform.DTO.Features.WorkflowSteps.Models;
    using DoWhatta.Platform.Entities;
    using DoWhatta.API.Repositories.Interface;
    using DoWhatta.API.Features.WorkflowSteps.Query;

    namespace DoWhatta.API.Features.WorkflowSteps.Handler
    {
        public class FindAllWorkflowStepHandler(IMapper mapper, IWorkflowStepRepository workflowStepRepository)
            : FindAllHandler<FindAllWorkflowStepQuery, WorkflowStepResponse, WorkflowStep, IWorkflowStepRepository>(mapper, workflowStepRepository);
    }