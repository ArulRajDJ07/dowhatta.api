    using AutoMapper;
    using DoWhatta.Platform.DTO.Features.FieldControls.Models;
    using DoWhatta.Platform.Entities;

    namespace DoWhatta.API.Features.FieldControls.Mapper
    {
        public class FieldControlMapper : Profile
        {
            public FieldControlMapper()
            {
                CreateMap<AddFieldControlRequest, FieldControl>();
                CreateMap<FieldControl, FieldControlResponse>();
            }
        }
    }