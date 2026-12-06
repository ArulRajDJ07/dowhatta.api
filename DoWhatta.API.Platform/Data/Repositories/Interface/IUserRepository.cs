using DoWhatta.Platform.Core.DependencyInjection;
using DoWhatta.Platform.Data.Base;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Data.Repositories.Interface
{
    public interface IUserRepository:IBaseRepository<UserDetail>,IscopedService
    {
        public Task<UserDetail?> GetUserDetail(string? PhoneNumber);
        
        public Task<UserDetail?> FindByLogin(string? email, long? phoneNumber);
    }
}
