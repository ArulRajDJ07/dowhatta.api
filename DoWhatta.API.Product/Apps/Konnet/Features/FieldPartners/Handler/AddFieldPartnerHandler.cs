using AutoMapper;
using DoWhatta.Platform.Data.Mediator.Handlers;
using DoWhatta.Platform.DTO.Features.FieldPartners.Models;
using DoWhatta.Platform.Entities;
using DoWhatta.API.Product.Apps.Konnet.Features.FieldPartners.Command;
using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;

namespace DoWhatta.API.Product.Apps.Konnet.Features.FieldPartners.Handler
    {
        public class AddFieldPartnerHandler(IMapper mapper, IFieldPartnerRepository fieldPartnerRepository)
            : BaseAddHandler<AddFieldPartnerCommand, AddFieldPartnerRequest, FieldPartner, IFieldPartnerRepository, FieldPartnerResponse>(mapper, fieldPartnerRepository);
        
        public class UpdateFieldPartnerHandler(IMapper mapper, IFieldPartnerRepository fieldPartnerRepository)
            : BaseUpdateHandler<UpdateFieldPartnerCommand, AddFieldPartnerRequest, FieldPartner, IFieldPartnerRepository, FieldPartnerResponse>(mapper, fieldPartnerRepository);
    }