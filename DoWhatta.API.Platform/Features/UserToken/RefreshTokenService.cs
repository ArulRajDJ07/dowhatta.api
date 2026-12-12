using System.Security.Cryptography;
using System.Text;
using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.Platform.Core.Authentication.JWT;
using DoWhatta.Platform.Core.DependencyInjection;
using DoWhatta.Platform.Entities;
using Microsoft.Extensions.Options;

namespace DoWhatta.API.Features.UserToken
{
    public enum RefreshTokenCheck { Valid, Unknown, Expired, Revoked, Reused }

    public sealed record RefreshTokenUse(RefreshTokenCheck Check, int UserId, int TokenId);

    public interface IRefreshTokenService
    {
        /// <summary>Creates and stores a new refresh token for the user; returns the token string to give the client.</summary>
        Task<string> Create(int userId, CancellationToken ct = default);

        /// <summary>
        /// Checks a refresh token and, when valid, revokes it so it can't be used again. A rotated token presented a
        /// second time (after the reuse grace period) revokes every live token of the user.
        /// </summary>
        Task<RefreshTokenUse> Consume(string refreshToken, CancellationToken ct = default);

        /// <summary>Links a consumed token to the one issued in its place.</summary>
        Task LinkReplacement(int consumedTokenId, string newRefreshToken, CancellationToken ct = default);

        /// <summary>Revokes one token (sign-out). Unknown or already revoked tokens are ignored.</summary>
        Task Revoke(string refreshToken, CancellationToken ct = default);

        /// <summary>Revokes every live token of the user, e.g. when the account is deactivated.</summary>
        Task RevokeAll(int userId, string reason, CancellationToken ct = default);
    }

    /// <summary>
    /// Refresh tokens kept in the UserRefreshToken table as SHA-256 hashes. Lifetime is JwtSettings.RefreshTokenLifetime
    /// in minutes, counted from each refresh, so a client that keeps refreshing stays signed in.
    /// </summary>
    public sealed class RefreshTokenService(
        IUserRefreshTokenRepository tokens,
        IJwtTokenService jwt,
        IOptions<JwtSettings> jwtSettings,
        TimeProvider clock) : IRefreshTokenService, IscopedService
    {
        /// <summary>Used when RefreshTokenLifetime is not set: 7 days.</summary>
        private const int DefaultLifetimeMinutes = 7 * 24 * 60;

        /// <summary>
        /// A rotated token presented again within this window is refused without revoking the user's other tokens,
        /// so two refreshes sent at once by the same client (e.g. two tabs) don't sign the user out everywhere.
        /// </summary>
        private static readonly TimeSpan ReuseGrace = TimeSpan.FromSeconds(30);

        /// <summary>Expired rows are deleted this long after expiry, when the user next signs in.</summary>
        private static readonly TimeSpan KeepExpired = TimeSpan.FromDays(7);

        public async Task<string> Create(int userId, CancellationToken ct = default)
        {
            var now = clock.GetUtcNow();
            var minutes = jwtSettings.Value.RefreshTokenLifetime > 0 ? jwtSettings.Value.RefreshTokenLifetime : DefaultLifetimeMinutes;
            var token = jwt.GenerateRefreshToken();

            await tokens.AddAsync(new UserRefreshToken
            {
                UserId = userId,
                TokenHash = Hash(token),
                ExpiresAt = now.AddMinutes(minutes),
                CreatedAt = now
            }, ct);
            await tokens.DeleteExpired(userId, now - KeepExpired, ct);
            return token;
        }

        public async Task<RefreshTokenUse> Consume(string refreshToken, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(refreshToken))
                return new(RefreshTokenCheck.Unknown, 0, 0);

            var stored = await tokens.FindByHash(Hash(refreshToken.Trim()), ct);
            if (stored is null)
                return new(RefreshTokenCheck.Unknown, 0, 0);

            var now = clock.GetUtcNow();
            if (stored.RevokedAt is not null)
                return await Refused(stored, now, ct);
            if (stored.ExpiresAt <= now)
                return new(RefreshTokenCheck.Expired, stored.UserId, stored.Id);

            // Conditional update: of two requests racing with the same token, only one wins.
            if (!await tokens.TryRevoke(stored.Id, "rotated", now, ct))
                return new(RefreshTokenCheck.Revoked, stored.UserId, stored.Id);

            return new(RefreshTokenCheck.Valid, stored.UserId, stored.Id);
        }

        public async Task LinkReplacement(int consumedTokenId, string newRefreshToken, CancellationToken ct = default)
        {
            var replacement = await tokens.FindByHash(Hash(newRefreshToken), ct);
            if (replacement is not null)
                await tokens.SetReplacedBy(consumedTokenId, replacement.Id, ct);
        }

        public async Task Revoke(string refreshToken, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(refreshToken)) return;
            var stored = await tokens.FindByHash(Hash(refreshToken.Trim()), ct);
            if (stored is not null)
                await tokens.TryRevoke(stored.Id, "logout", clock.GetUtcNow(), ct);
        }

        public Task RevokeAll(int userId, string reason, CancellationToken ct = default) =>
            tokens.RevokeAllForUser(userId, reason, clock.GetUtcNow(), ct);

        private async Task<RefreshTokenUse> Refused(UserRefreshToken stored, DateTimeOffset now, CancellationToken ct)
        {
            var rotated = stored.RevokedReason == "rotated";
            if (rotated && stored.RevokedAt < now - ReuseGrace)
            {
                // A token that was already exchanged is back: someone else may hold a copy. End every session of the user.
                await tokens.RevokeAllForUser(stored.UserId, "reuse", now, ct);
                return new(RefreshTokenCheck.Reused, stored.UserId, stored.Id);
            }
            return new(RefreshTokenCheck.Revoked, stored.UserId, stored.Id);
        }

        private static string Hash(string token) =>
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    }
}
