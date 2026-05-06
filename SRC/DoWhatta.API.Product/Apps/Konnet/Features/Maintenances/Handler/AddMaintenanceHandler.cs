using AutoMapper;
using DoWhatta.Platform.Data.Mediator.Handlers;
using DoWhatta.Platform.DTO.Features.Maintenances.Models;
using DoWhatta.Platform.Entities;
using DoWhatta.API.Product.Apps.Konnet.Features.Maintenances.Command;
using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;

namespace DoWhatta.API.Product.Apps.Konnet.Features.Maintenances.Handler
    {
        public class AddMaintenanceHandler(IMapper mapper, IMaintenanceRepository maintenanceRepository)
            : BaseAddHandler<AddMaintenanceCommand, AddMaintenanceRequest, Maintenance, IMaintenanceRepository, MaintenanceResponse>(mapper, maintenanceRepository);
        
        public class UpdateMaintenanceHandler(IMapper mapper, IMaintenanceRepository maintenanceRepository)
            : BaseUpdateHandler<UpdateMaintenanceCommand, AddMaintenanceRequest, Maintenance, IMaintenanceRepository, MaintenanceResponse>(mapper, maintenanceRepository);
    }