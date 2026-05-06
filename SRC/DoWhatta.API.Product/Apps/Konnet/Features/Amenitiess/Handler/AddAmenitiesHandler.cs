using AutoMapper;
using DoWhatta.Platform.Data.Mediator.Handlers;
using DoWhatta.Platform.DTO.Features.Amenitiess.Models;
using DoWhatta.Platform.Entities;
using DoWhatta.API.Product.Apps.Konnet.Features.Amenitiess.Command;
using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;

namespace DoWhatta.API.Product.Apps.Konnet.Features.Amenitiess.Handler
    {
        public class AddAmenitiesHandler(IMapper mapper, IAmenitiesRepository amenitiesRepository)
            : BaseAddHandler<AddAmenitiesCommand, AddAmenitiesRequest, Amenities, IAmenitiesRepository, AmenitiesResponse>(mapper, amenitiesRepository);
        
        public class UpdateAmenitiesHandler(IMapper mapper, IAmenitiesRepository amenitiesRepository)
            : BaseUpdateHandler<UpdateAmenitiesCommand, AddAmenitiesRequest, Amenities, IAmenitiesRepository, AmenitiesResponse>(mapper, amenitiesRepository);
    }