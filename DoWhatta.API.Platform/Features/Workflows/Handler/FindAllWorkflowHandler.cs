    using AutoMapper;
    using DoWhatta.Platform.Data.Mediator.Handlers;
    using DoWhatta.Platform.DTO.Features.Workflows.Models;
    using DoWhatta.Platform.Entities;
    using DoWhatta.API.Repositories.Interface;
    using DoWhatta.API.Features.Workflows.Query;

    namespace DoWhatta.API.Features.Workflows.Handler
    {
        public class FindAllWorkflowHandler(IMapper mapper, IWorkflowRepository workflowRepository)
            : FindAllHandler<FindAllWorkflowQuery, WorkflowResponse, Workflow, IWorkflowRepository>(mapper, workflowRepository);
    }