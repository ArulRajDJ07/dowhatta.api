    using DoWhatta.Platform.Data.Mediator.BaseCommands;
    using DoWhatta.Platform.DTO.Features.Maintenances.Models;

    namespace DoWhatta.API.Features.Maintenances.Command
    {
        public record DeleteMaintenanceCommand(long Id) : BaseDeleteCommand<long>(Id);
    }