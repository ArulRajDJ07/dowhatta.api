    using DoWhatta.Platform.Data.Mediator.BaseCommands;
    using DoWhatta.Platform.DTO.Features.Amenitiess.Models;

    namespace DoWhatta.API.Features.Amenitiess.Command
    {
        public record BulkAddAmenitiesCommand(BulkAddAmenitiesRequest amenitiesRequest)
            : BaseAddCommand<BulkAddAmenitiesRequest, int>(amenitiesRequest);
    }