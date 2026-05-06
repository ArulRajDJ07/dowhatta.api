using DoWhatta.Platform.Core.DependencyInjection;
using DoWhatta.Platform.Data.Base;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Data.Repositories.Interface;

public interface IPageFieldRepository : IBaseRepository<PageField>, IscopedService
{
    // Add custom methods here if needed

    public Task<int> AddRangeAsync(ICollection<PageField> fieldslist);
    public Task<List<PageField>> GetallFields(int SectionID);
    public Task<PageField?> FindByFieldByID(int FieldId, int? SectionID);
}