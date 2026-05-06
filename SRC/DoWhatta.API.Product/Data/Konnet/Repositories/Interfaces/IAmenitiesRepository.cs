using DoWhatta.Platform.Data.Base;
using DoWhatta.Platform.Core.DependencyInjection;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;

    public interface IAmenitiesRepository : IBaseRepository<Amenities>, IscopedService
    {
        // Add custom methods here if needed

        public Task<int> AddRangeAsync(ICollection<Amenities> eventList);
    }