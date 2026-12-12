using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.Platform.Data.Base;
using DoWhatta.Platform.Entities;
using Microsoft.EntityFrameworkCore;

namespace DoWhatta.API.Data.Repositories
{
    public class UserRefreshTokenRepository(DoWhattaDBContext context)
        : BaseRepository<UserRefreshToken>(context), IUserRefreshTokenRepository
    {
        public Task<UserRefreshToken?> FindByHash(string tokenHash, CancellationToken ct = default) =>
            DbSet.AsNoTracking().FirstOrDefaultAsync(t => t.TokenHash == tokenHash, ct);

        public async Task<bool> TryRevoke(int tokenId, string reason, DateTimeOffset now, CancellationToken ct = default) =>
            await DbSet.Where(t => t.Id == tokenId && t.RevokedAt == null)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(t => t.RevokedAt, now)
                    .SetProperty(t => t.RevokedReason, reason)
                    .SetProperty(t => t.ModifiedAt, now), ct) == 1;

        public Task SetReplacedBy(int tokenId, int replacedByTokenId, CancellationToken ct = default) =>
            DbSet.Where(t => t.Id == tokenId)
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.ReplacedByTokenId, replacedByTokenId), ct);

        public Task<int> RevokeAllForUser(int userId, string reason, DateTimeOffset now, CancellationToken ct = default) =>
            DbSet.Where(t => t.UserId == userId && t.RevokedAt == null && t.ExpiresAt > now)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(t => t.RevokedAt, now)
                    .SetProperty(t => t.RevokedReason, reason)
                    .SetProperty(t => t.ModifiedAt, now), ct);

        public Task DeleteExpired(int userId, DateTimeOffset before, CancellationToken ct = default) =>
            DbSet.Where(t => t.UserId == userId && t.ExpiresAt < before).ExecuteDeleteAsync(ct);
    }
}
