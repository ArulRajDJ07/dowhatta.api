using DoWhatta.Platform.Data.Base;
using DoWhatta.Platform.Entities;
using DoWhatta.API.Data.Repositories.Interface;
using Microsoft.EntityFrameworkCore;

namespace DoWhatta.API.Data.Repositories;

public class PageFieldRepository(DoWhattaDBContext context)
    : BaseRepository<PageField>(context), IPageFieldRepository
{
    private readonly DoWhattaDBContext _context = context;

    public async Task<int> AddRangeAsync(ICollection<PageField> fieldslist)
    {
        await DbSet.AddRangeAsync(fieldslist);
        return await _context.SaveChangesAsync();
    }

    public async Task<PageField?> FindByFieldByID(int FieldId, int? SectionID)
    {
        return await DbSet.AsNoTracking()
           .FirstOrDefaultAsync(t =>
               t.Id == FieldId &&
               (SectionID == null || SectionID == 0 || t.PageSectionId == SectionID));
    }
    public async Task<List<PageField>> GetallFields(int SectionID)
    {
        return await DbSet.AsNoTracking().Where(x => x.PageSectionId == SectionID).OrderBy(x => x.DisplayOrder).ToListAsync();
    }

}