    using DoWhatta.Platform.Data.Base;
    using DoWhatta.Platform.Core.DependencyInjection;
    using DoWhatta.Platform.Entities;

    namespace DoWhatta.API.Repositories.Interface;

public interface IPageSectionRepository : IBaseRepository<PageSection>, IscopedService
{
    // Add custom methods here if needed

    public Task<int> AddRangeAsync(ICollection<PageSection> sectionlist);
    public Task<List<PageSection>> GetallPageSections(int PageId);
    public Task<PageSection?> FindByPageSectionByID(int PageSectionId, int? PageId);
}