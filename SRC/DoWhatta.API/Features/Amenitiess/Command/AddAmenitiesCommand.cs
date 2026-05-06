    using DoWhatta.Platform.Data.Mediator.BaseCommands;
    using DoWhatta.Platform.DTO.Features.Amenitiess.Models;

    namespace DoWhatta.API.Features.Amenitiess.Command
    {
        public record AddAmenitiesCommand(AddAmenitiesRequest amenitiesRequest)
            : BaseAddCommand<AddAmenitiesRequest, AmenitiesResponse>(amenitiesRequest);
    }