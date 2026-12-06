    using AutoMapper;
    using DoWhatta.Platform.DTO.Features.FieldControls.Models;
    using DoWhatta.Platform.Entities;

    namespace DoWhatta.API.Features.FieldControls.Mapper
    {
        public class FieldControlMapper : Profile
        {
            public FieldControlMapper()
            {
                CreateMap<AddFieldControlRequest, FieldControl>()
                    .ForMember(d => d.Icon, o => o.Condition(s => s.Icon != null)); // keep the current icon when none is sent
                CreateMap<FieldControl, FieldControlResponse>();
            }
        }
    }