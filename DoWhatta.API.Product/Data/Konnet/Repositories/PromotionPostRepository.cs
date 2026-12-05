using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;
using DoWhatta.Platform.Data.Base;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Product.Data.Konnet.Repositories;

public class PromotionPostRepository(DoWhattaProductDBContext context)
    : BaseRepository<PromotionPost>(context), IPromotionPostRepository
{
}
