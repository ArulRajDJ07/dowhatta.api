    using DoWhatta.Platform.Data.Base;
    using DoWhatta.Platform.Entities;
    using DoWhatta.API.Repositories.Interface;

    namespace DoWhatta.API.Data.Repositories;

    public class MaintenanceRepository(DoWhattaProductDBContext context)
        : BaseRepository<Maintenance>(context), IMaintenanceRepository
    {
    }