    using DoWhatta.Platform.Data.Mediator.BaseCommands;
    using DoWhatta.Platform.DTO.Features.Maintenances.Models;

    namespace DoWhatta.API.Features.Maintenances.Command
    {
        public record BulkAddMaintenanceCommand(BulkAddMaintenanceRequest maintenanceRequest)
            : BaseAddCommand<BulkAddMaintenanceRequest, int>(maintenanceRequest);
    }