    using AutoMapper;
    using DoWhatta.Platform.Data.Mediator.Handlers;
    using DoWhatta.Platform.DTO.Features.Maintenances.Models;
    using DoWhatta.Platform.Entities;
    using DoWhatta.API.Repositories.Interface;
    using DoWhatta.API.Features.Maintenances.Query;

    namespace DoWhatta.API.Features.Maintenances.Handler
    {
        public class FindAllMaintenanceHandler(IMapper mapper, IMaintenanceRepository maintenanceRepository)
            : FindAllHandler<FindAllMaintenanceQuery, MaintenanceResponse, Maintenance, IMaintenanceRepository>(mapper, maintenanceRepository);
    }