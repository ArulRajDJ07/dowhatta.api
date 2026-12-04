using DoWhatta.Platform.Data.Base;
using DoWhatta.Platform.Entities;
using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;

namespace DoWhatta.API.Product.Data.Konnet.Repositories;

    public class FieldPartnerRepository(DoWhattaProductDBContext context)
        : BaseRepository<FieldPartner>(context), IFieldPartnerRepository
    {
    }