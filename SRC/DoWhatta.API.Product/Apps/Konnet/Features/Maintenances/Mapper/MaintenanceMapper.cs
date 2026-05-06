using AutoMapper;
using DoWhatta.Platform.DTO.Features.Maintenances.Models;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Product.Apps.Konnet.Features.Maintenances.Mapper
    {
        public class MaintenanceMapper : Profile
        {
            public MaintenanceMapper()
            {
                CreateMap<AddMaintenanceRequest, Maintenance>();
                CreateMap<Maintenance, MaintenanceResponse>();
            }
        }
    }