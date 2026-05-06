using DoWhatta.Platform.Data.Mediator.BaseCommands;
using DoWhatta.Platform.DTO.Features.Maintenances.Models;

namespace DoWhatta.API.Product.Apps.Konnet.Features.Maintenances.Command
    {
        public record BulkAddMaintenanceCommand(BulkAddMaintenanceRequest maintenanceRequest)
            : BaseAddCommand<BulkAddMaintenanceRequest, int>(maintenanceRequest);
    }