using DoWhatta.Platform.Data.Base;
using DoWhatta.Platform.Entities;
using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;

namespace DoWhatta.API.Product.Data.Konnet.Repositories;

    public class ApartmentsRepository(DoWhattaProductDBContext context)
        : BaseRepository<Apartments>(context), IApartmentsRepository
    {
    }