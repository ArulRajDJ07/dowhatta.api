using AutoMapper;
using DoWhatta.API.Product.Apps.Konnet.Features.FieldPartners.Query;
using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;
using DoWhatta.Platform.Data.Mediator.Handlers;
using DoWhatta.Platform.DTO.Features.FieldPartners.Models;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Product.Apps.Konnet.Features.FieldPartners.Handler
{
    public class FindAllFieldPartnerHandler(IMapper mapper, IFieldPartnerRepository fieldPartnerRepository)
        : FindAllHandler<FindAllFieldPartnerQuery, FieldPartnerResponse, FieldPartner, IFieldPartnerRepository>(mapper, fieldPartnerRepository);
}
