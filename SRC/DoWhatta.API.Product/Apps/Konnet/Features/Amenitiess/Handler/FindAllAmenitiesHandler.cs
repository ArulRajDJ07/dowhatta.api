using AutoMapper;
using DoWhatta.Platform.Data.Mediator.Handlers;
using DoWhatta.Platform.DTO.Features.Amenitiess.Models;
using DoWhatta.Platform.Entities;
using DoWhatta.API.Product.Apps.Konnet.Features.Amenitiess.Query;
using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;

namespace DoWhatta.API.Product.Apps.Konnet.Features.Amenitiess.Handler
    {
        public class FindAllAmenitiesHandler(IMapper mapper, IAmenitiesRepository amenitiesRepository)
            : FindAllHandler<FindAllAmenitiesQuery, AmenitiesResponse, Amenities, IAmenitiesRepository>(mapper, amenitiesRepository);
    }