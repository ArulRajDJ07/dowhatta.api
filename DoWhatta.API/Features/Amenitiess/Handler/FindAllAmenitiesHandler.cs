    using AutoMapper;
    using DoWhatta.Platform.Data.Mediator.Handlers;
    using DoWhatta.Platform.DTO.Features.Amenitiess.Models;
    using DoWhatta.Platform.Entities;
    using DoWhatta.API.Repositories.Interface;
    using DoWhatta.API.Features.Amenitiess.Query;

namespace DoWhatta.API.Features.Amenitiess.Handler
    {
        public class FindAllAmenitiesHandler(IMapper mapper, IAmenitiesRepository amenitiesRepository)
            : FindAllHandler<FindAllAmenitiesQuery, AmenitiesResponse, Amenities, IAmenitiesRepository>(mapper, amenitiesRepository);
    }