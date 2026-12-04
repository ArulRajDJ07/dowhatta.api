    using AutoMapper;
    using DoWhatta.Platform.Data.Mediator.Handlers;
    using DoWhatta.Platform.DTO.Features.FieldPartners.Models;
    using DoWhatta.Platform.Entities;
    using DoWhatta.API.Repositories.Interface;
    using DoWhatta.API.Features.FieldPartners.Command;

    namespace DoWhatta.API.Features.FieldPartners.Handler
    {
        public class AddFieldPartnerHandler(IMapper mapper, IFieldPartnerRepository fieldPartnerRepository)
            : BaseAddHandler<AddFieldPartnerCommand, AddFieldPartnerRequest, FieldPartner, IFieldPartnerRepository, FieldPartnerResponse>(mapper, fieldPartnerRepository);
    }