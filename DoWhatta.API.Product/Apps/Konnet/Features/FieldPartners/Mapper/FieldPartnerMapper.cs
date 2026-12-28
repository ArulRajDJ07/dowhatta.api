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
                CreateMap<FieldPartner, FieldPartnerResponse>()
                    .ForMember(d => d.PartnerType, o => o.MapFrom(s => PartnerTypes.Normalize(s.PartnerType) ?? PartnerTypes.Standard));   // never blank
            }
        }
    }