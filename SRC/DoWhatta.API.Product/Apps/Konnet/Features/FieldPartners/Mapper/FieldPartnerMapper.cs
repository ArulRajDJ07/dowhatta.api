using AutoMapper;
using DoWhatta.Platform.DTO.Features.FieldPartners.Models;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Product.Apps.Konnet.Features.FieldPartners.Mapper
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