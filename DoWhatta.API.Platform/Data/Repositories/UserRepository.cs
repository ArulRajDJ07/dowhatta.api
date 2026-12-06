using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.Platform.Data.Base;
using DoWhatta.Platform.Entities;
using Microsoft.EntityFrameworkCore;

namespace DoWhatta.API.Data.Repositories
{
    public class UserRepository(DoWhattaDBContext applicationDbContext) : BaseRepository<UserDetail>(applicationDbContext), IUserRepository
    {
        public async Task<UserDetail?> GetUserDetail(string? PhoneNumber)
        {
            return await DbSet.AsNoTracking().FirstOrDefaultAsync(x => string.Equals(x.PhoneNumber, PhoneNumber));
        }
        /// <summary>The user with this email (user name) or phone number; the password is checked by the caller.</summary>
        public async Task<UserDetail?> FindByLogin(string? email, long? phoneNumber)
        {
            if (!string.IsNullOrWhiteSpace(email))
                return await DbSet.FirstOrDefaultAsync(user => user.UserName == email);
            if (phoneNumber.HasValue)
                return await DbSet.FirstOrDefaultAsync(user => user.PhoneNumber == phoneNumber);
            return null;
        }
    }
}
