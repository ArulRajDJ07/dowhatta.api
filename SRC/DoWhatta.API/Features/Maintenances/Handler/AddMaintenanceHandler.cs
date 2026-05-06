    using AutoMapper;
    using DoWhatta.Platform.Data.Mediator.Handlers;
    using DoWhatta.Platform.DTO.Features.Maintenances.Models;
    using DoWhatta.Platform.Entities;
    using DoWhatta.API.Repositories.Interface;
    using DoWhatta.API.Features.Maintenances.Command;

    namespace DoWhatta.API.Features.Maintenances.Handler
    {
        public class AddMaintenanceHandler(IMapper mapper, IMaintenanceRepository maintenanceRepository)
            : BaseAddHandler<AddMaintenanceCommand, AddMaintenanceRequest, Maintenance, IMaintenanceRepository, MaintenanceResponse>(mapper, maintenanceRepository);
    }