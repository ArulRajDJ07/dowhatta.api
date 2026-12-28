using DoWhatta.Platform.Core.DependencyInjection;
using DoWhatta.Platform.Data.Base;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;

public interface IFieldPartnerLocationRepository : IBaseRepository<FieldPartnerLocation>, IscopedService
{
}
