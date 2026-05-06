using DoWhatta.Platform.Data.Mediator.Queries;
using DoWhatta.Platform.DTO.Features.Maintenances.Models;

namespace DoWhatta.API.Product.Apps.Konnet.Features.Maintenances.Query
    {
        public record FindAllMaintenanceQuery : BaseFindAllQuery<MaintenanceResponse>;
    }