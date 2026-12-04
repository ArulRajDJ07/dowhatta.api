using DoWhatta.Platform.Data.Base;
using DoWhatta.Platform.Core.DependencyInjection;
using DoWhatta.Platform.Entities;
using DoWhatta.Platform.DTO.Features.Events.Models;

namespace DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;

    public interface IEventRepository : IBaseRepository<Event>, IscopedService
    {
        // Add custom methods here if needed

        public Task<int> AddRangeAsync(ICollection<Event> eventList);
    }