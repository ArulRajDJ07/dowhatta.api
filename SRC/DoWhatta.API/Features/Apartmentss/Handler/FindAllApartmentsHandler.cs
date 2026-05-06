using AutoMapper;
using DoWhatta.API.Features.Apartmentss.Query;
using DoWhatta.API.Features.Organizations.Query;
using DoWhatta.API.Repositories.Interface;
using DoWhatta.Platform.Data.Mediator.Handlers;
using DoWhatta.Platform.DTO.Features.Apartmentss.Models;
using DoWhatta.Platform.DTO.Features.Organizations.Models;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Features.Apartmentss.Handler
{
    public class
        FindAllApartmentsHandler(IMapper mapper, IApartmentsRepository repository)
      : FindAllHandler<FindAllApartmentsQuery, ApartmentsResponse, Apartments, IApartmentsRepository>(mapper, repository);
}
