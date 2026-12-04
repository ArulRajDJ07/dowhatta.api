    using DoWhatta.Platform.Data.Base;
    using DoWhatta.Platform.Entities;
    using DoWhatta.API.Repositories.Interface;

namespace DoWhatta.API.Data.Repositories;

public class AmenitiesRepository(DoWhattaProductDBContext context)
    : BaseRepository<Amenities>(context), IAmenitiesRepository
{
    public async Task<int> AddRangeAsync(ICollection<Amenities> eventList)
    {
        await DbSet.AddRangeAsync(eventList);
        return await context.SaveChangesAsync();
    }
}    
