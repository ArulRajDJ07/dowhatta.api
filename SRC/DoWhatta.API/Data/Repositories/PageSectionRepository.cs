    using DoWhatta.Platform.Data.Base;
    using DoWhatta.Platform.Entities;
    using DoWhatta.API.Repositories.Interface;
using DoWhatta.API.Data;
using DoWhatta.API.Data.Repositories.Interface;
using Microsoft.EntityFrameworkCore;

namespace DoWhatta.API.Repositories;


      public class PageSectionRepository(DoWhattaDBContext applicationDbContext)
        : BaseRepository<PageSection>(applicationDbContext), IPageSectionRepository
{
    private readonly DoWhattaDBContext _context = applicationDbContext;
    public async Task<PageSection?> FindByPageSectionByID(int PageSectionId, int? PageId)
    {
        return await DbSet.AsNoTracking()
           .FirstOrDefaultAsync(t =>
               t.Id == PageSectionId &&
               (PageId == null || PageId == 0 || t.FeaturePageId == PageId));
    }

    public async Task<int> AddRangeAsync(ICollection<PageSection> sectionlist)
    {
        await DbSet.AddRangeAsync(sectionlist);
        return await _context.SaveChangesAsync();
    }

    public async Task<List<PageSection>> GetallPageSections(int PageId)
    {
        return await DbSet.AsNoTracking().Where(x => x.FeaturePageId == PageId).OrderBy(x => x.DisplayOrder).ToListAsync();
    }
}