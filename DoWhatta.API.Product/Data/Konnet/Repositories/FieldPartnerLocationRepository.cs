using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;
using DoWhatta.Platform.Data.Base;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Product.Data.Konnet.Repositories;

public class FieldPartnerLocationRepository(DoWhattaProductDBContext context)
    : BaseRepository<FieldPartnerLocation>(context), IFieldPartnerLocationRepository
{
}
