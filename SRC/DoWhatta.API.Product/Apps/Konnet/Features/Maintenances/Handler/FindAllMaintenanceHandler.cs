using AutoMapper;
using DoWhatta.Platform.Data.Mediator.Handlers;
using DoWhatta.Platform.DTO.Features.Maintenances.Models;
using DoWhatta.Platform.Entities;
using DoWhatta.API.Product.Apps.Konnet.Features.Maintenances.Query;
using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;

namespace DoWhatta.API.Product.Apps.Konnet.Features.Maintenances.Handler
    {
        public class FindAllMaintenanceHandler(IMapper mapper, IMaintenanceRepository maintenanceRepository)
            : FindAllHandler<FindAllMaintenanceQuery, MaintenanceResponse, Maintenance, IMaintenanceRepository>(mapper, maintenanceRepository);
    }