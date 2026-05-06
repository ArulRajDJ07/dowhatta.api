using DoWhatta.Platform.Data.Base;
using DoWhatta.Platform.Entities;
using DoWhatta.Platform.DTO.Features.Events.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Azure.Amqp.Framing;
using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;

namespace DoWhatta.API.Product.Data.Konnet.Repositories;

public class EventRepository(DoWhattaProductDBContext context)
    : BaseRepository<Event>(context), IEventRepository
{
    public async Task<int> AddRangeAsync(ICollection<Event> eventList)
    {
        await DbSet.AddRangeAsync(eventList);
        return await context.SaveChangesAsync();
    }

}