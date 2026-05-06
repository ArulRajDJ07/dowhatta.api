    using AutoMapper;
    using DoWhatta.Platform.DTO.Features.WorkflowSteps.Models;
    using DoWhatta.Platform.Entities;

    namespace DoWhatta.API.Features.WorkflowSteps.Mapper
    {
        public class WorkflowStepMapper : Profile
        {
            public WorkflowStepMapper()
            {
                CreateMap<AddWorkflowStepRequest, WorkflowStep>();
                CreateMap<WorkflowStep, WorkflowStepResponse>();
            }
        }
    }