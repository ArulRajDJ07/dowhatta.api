    using AutoMapper;
    using DoWhatta.Platform.Data.Mediator.Handlers;
    using DoWhatta.Platform.DTO.Features.Amenitiess.Models;
    using DoWhatta.Platform.Entities;
    using DoWhatta.API.Repositories.Interface;
    using DoWhatta.API.Features.Amenitiess.Command;

    namespace DoWhatta.API.Features.Amenitiess.Handler
    {
        public class AddAmenitiesHandler(IMapper mapper, IAmenitiesRepository amenitiesRepository)
            : BaseAddHandler<AddAmenitiesCommand, AddAmenitiesRequest, Amenities, IAmenitiesRepository, AmenitiesResponse>(mapper, amenitiesRepository);
    }