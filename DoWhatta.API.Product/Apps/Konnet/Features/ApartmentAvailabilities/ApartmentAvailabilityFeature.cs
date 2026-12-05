using AutoMapper;
using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;
using DoWhatta.Platform.Data.Mediator.BaseCommands;
using DoWhatta.Platform.Data.Mediator.Handlers;
using DoWhatta.Platform.Data.Mediator.Queries;
using DoWhatta.Platform.DTO.Features.ApartmentAvailabilities.Models;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Product.Apps.Konnet.Features.ApartmentAvailabilities
{
    public record FindAllApartmentAvailabilityQuery : BaseFindAllQuery<ApartmentAvailabilityResponse>;

    public record AddApartmentAvailabilityCommand(AddApartmentAvailabilityRequest Request)
        : BaseAddCommand<AddApartmentAvailabilityRequest, ApartmentAvailabilityResponse>(Request);

    public record UpdateApartmentAvailabilityCommand(AddApartmentAvailabilityRequest Request)
        : BaseUpdateCommand<AddApartmentAvailabilityRequest, ApartmentAvailabilityResponse>(Request);

    public class FindAllApartmentAvailabilityHandler(IMapper mapper, IApartmentAvailabilityRepository repository)
        : FindAllHandler<FindAllApartmentAvailabilityQuery, ApartmentAvailabilityResponse, ApartmentAvailability, IApartmentAvailabilityRepository>(mapper, repository);

    public class AddApartmentAvailabilityHandler(IMapper mapper, IApartmentAvailabilityRepository repository)
        : BaseAddHandler<AddApartmentAvailabilityCommand, AddApartmentAvailabilityRequest, ApartmentAvailability, IApartmentAvailabilityRepository, ApartmentAvailabilityResponse>(mapper, repository);

    public class UpdateApartmentAvailabilityHandler(IMapper mapper, IApartmentAvailabilityRepository repository)
        : BaseUpdateHandler<UpdateApartmentAvailabilityCommand, AddApartmentAvailabilityRequest, ApartmentAvailability, IApartmentAvailabilityRepository, ApartmentAvailabilityResponse>(mapper, repository);

    public class ApartmentAvailabilityMapper : Profile
    {
        public ApartmentAvailabilityMapper()
        {
            // OrganizationId is never taken from the request; the DbContext sets it from the token.
            CreateMap<AddApartmentAvailabilityRequest, ApartmentAvailability>().ForMember(d => d.OrganizationId, o => o.Ignore());
            CreateMap<ApartmentAvailability, ApartmentAvailabilityResponse>();
        }
    }
}
