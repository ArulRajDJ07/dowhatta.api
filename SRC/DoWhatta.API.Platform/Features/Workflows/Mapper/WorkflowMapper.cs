    using AutoMapper;
    using DoWhatta.Platform.DTO.Features.Workflows.Models;
    using DoWhatta.Platform.Entities;

    namespace DoWhatta.API.Features.Workflows.Mapper
    {
        public class WorkflowMapper : Profile
        {
            public WorkflowMapper()
            {
                CreateMap<AddWorkflowRequest, Workflow>();
                CreateMap<Workflow, WorkflowResponse>();
            }
        }
    }