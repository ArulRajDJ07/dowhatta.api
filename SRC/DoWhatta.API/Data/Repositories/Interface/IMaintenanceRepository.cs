    using DoWhatta.Platform.Data.Base;
    using DoWhatta.Platform.Core.DependencyInjection;
    using DoWhatta.Platform.Entities;

    namespace DoWhatta.API.Repositories.Interface;

    public interface IMaintenanceRepository : IBaseRepository<Maintenance>, IscopedService
    {
        // Add custom methods here if needed
    }