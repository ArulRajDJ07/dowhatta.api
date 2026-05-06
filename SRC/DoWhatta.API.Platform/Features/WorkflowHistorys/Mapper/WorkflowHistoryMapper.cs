    using AutoMapper;
    using DoWhatta.Platform.DTO.Features.WorkflowHistorys.Models;
    using DoWhatta.Platform.Entities;

    namespace DoWhatta.API.Features.WorkflowHistorys.Mapper
    {
        public class WorkflowHistoryMapper : Profile
        {
            public WorkflowHistoryMapper()
            {
                CreateMap<AddWorkflowHistoryRequest, WorkflowHistory>();
                CreateMap<WorkflowHistory, WorkflowHistoryResponse>();
            }
        }
    }