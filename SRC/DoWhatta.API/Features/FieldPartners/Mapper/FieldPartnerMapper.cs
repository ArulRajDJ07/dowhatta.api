    using AutoMapper;
    using DoWhatta.Platform.DTO.Features.FieldPartners.Models;
    using DoWhatta.Platform.Entities;

    namespace DoWhatta.API.Features.FieldPartners.Mapper
    {
        public class FieldPartnerMapper : Profile
        {
            public FieldPartnerMapper()
            {
                CreateMap<AddFieldPartnerRequest, FieldPartner>();
                CreateMap<FieldPartner, FieldPartnerResponse>();
            }
        }
    }