    using DoWhatta.Platform.Data.Base;
    using DoWhatta.Platform.Entities;
    using DoWhatta.API.Repositories.Interface;

    namespace DoWhatta.API.Data.Repositories;

    public class ApartmentsRepository(DoWhattaProductDBContext context)
        : BaseRepository<Apartments>(context), IApartmentsRepository
    {
    }