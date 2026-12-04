using DoWhatta.Platform.Data.Mediator.BaseCommands;
using DoWhatta.Platform.DTO.Features.Maintenances.Models;

namespace DoWhatta.API.Product.Apps.Konnet.Features.Maintenances.Command
    {
        public record AddMaintenanceCommand(AddMaintenanceRequest maintenanceRequest)
            : BaseAddCommand<AddMaintenanceRequest, MaintenanceResponse>(maintenanceRequest);
        
        public record UpdateMaintenanceCommand(AddMaintenanceRequest maintenanceRequest)
            : BaseUpdateCommand<AddMaintenanceRequest, MaintenanceResponse>(maintenanceRequest);
    }