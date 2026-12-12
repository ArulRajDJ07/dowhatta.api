using DoWhatta.Platform.Core.DependencyInjection;
using DoWhatta.Platform.Data.Base;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Data.Repositories.Interface
{
    public interface IUserRefreshTokenRepository : IBaseRepository<UserRefreshToken>, IscopedService
    {
        Task<UserRefreshToken?> FindByHash(string tokenHash, CancellationToken ct = default);

        /// <summary>Revokes the token only if nobody revoked it first; false when it was already revoked.</summary>
        Task<bool> TryRevoke(int tokenId, string reason, DateTimeOffset now, CancellationToken ct = default);

        Task SetReplacedBy(int tokenId, int replacedByTokenId, CancellationToken ct = default);

        /// <summary>Revokes every live token of the user. Returns how many.</summary>
        Task<int> RevokeAllForUser(int userId, string reason, DateTimeOffset now, CancellationToken ct = default);

        /// <summary>Deletes the user's tokens that expired before <paramref name="before"/>.</summary>
        Task DeleteExpired(int userId, DateTimeOffset before, CancellationToken ct = default);
    }
}
