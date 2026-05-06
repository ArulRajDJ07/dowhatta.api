    using DoWhatta.Platform.Data.Mediator.Queries;
    using DoWhatta.Platform.DTO.Features.Maintenances.Models;

    namespace DoWhatta.API.Features.Maintenances.Query
    {
        public record FindAllMaintenanceQuery : BaseFindAllQuery<MaintenanceResponse>;
    }