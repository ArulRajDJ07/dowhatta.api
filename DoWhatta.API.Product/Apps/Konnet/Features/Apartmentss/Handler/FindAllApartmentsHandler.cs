using AutoMapper;
using DoWhatta.API.Product.Apps.Konnet.Features.Apartmentss.Query;
using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;
using DoWhatta.Platform.Data.Mediator.Handlers;
using DoWhatta.Platform.DTO.Features.Apartmentss.Models;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Product.Apps.Konnet.Features.Apartmentss.Handler
{
    public class
        FindAllApartmentsHandler(IMapper mapper, IApartmentsRepository repository)
      : FindAllHandler<FindAllApartmentsQuery, ApartmentsResponse, Apartments, IApartmentsRepository>(mapper, repository);
}
