    using DoWhatta.Platform.Data.Base;
    using DoWhatta.Platform.Core.DependencyInjection;
    using DoWhatta.Platform.Entities;

    namespace DoWhatta.API.Repositories.Interface;

public interface IProductNavigationRepository : IBaseRepository<ProductNavigation>, IscopedService
{
    // Add custom methods here if needed

    public Task<int> AddRangeAsync(ICollection<ProductNavigation> fieldslist);
    public Task<List<ProductNavigation>> GetAllAsync(int ProductId);
    public Task<ProductNavigation?> FindByFieldByID(int NavigationId, int? ProductId);
}