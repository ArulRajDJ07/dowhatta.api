using DoWhatta.Platform.Data.Mediator.BaseCommands;
using DoWhatta.Platform.DTO.Features.Amenitiess.Models;

namespace DoWhatta.API.Product.Apps.Konnet.Features.Amenitiess.Command
    {
        public record AddAmenitiesCommand(AddAmenitiesRequest amenitiesRequest)
            : BaseAddCommand<AddAmenitiesRequest, AmenitiesResponse>(amenitiesRequest);
        
        public record UpdateAmenitiesCommand(AddAmenitiesRequest amenitiesRequest)
            : BaseUpdateCommand<AddAmenitiesRequest, AmenitiesResponse>(amenitiesRequest);
    }