using DoWhatta.Platform.Data.Base;
using DoWhatta.Platform.Core.DependencyInjection;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;

    public interface IApartmentsRepository : IBaseRepository<Apartments>, IscopedService
    {
        // Add custom methods here if needed
    }