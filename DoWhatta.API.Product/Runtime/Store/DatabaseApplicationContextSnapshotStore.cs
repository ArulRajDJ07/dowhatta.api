using System.Collections.Concurrent;
using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;
using DoWhatta.Platform.Core.Runtime.Abstractions;
using DoWhatta.Platform.Core.Runtime.Settings;
using DoWhatta.Platform.DTO.Runtime.Models;
using Microsoft.Extensions.Options;

namespace DoWhatta.API.Product.Runtime.Store
{
    /// <summary>
    /// Runtime snapshot store backed by the ApplicationContextSnapshot table, read through the Product context
    /// (<c>DoWhattaProductDBContext</c>). Selected with <c>Runtime:SnapshotProvider = "Database"</c>.
    /// </summary>
    /// <remarks>
    /// Read-only. Registered as a singleton (like the file store), so each read opens its own DI scope for the
    /// scoped repository. Results are cached for <c>Runtime:SnapshotCacheSeconds</c>; a new publish shows up
    /// after the cache entry expires.
    /// </remarks>
    public sealed class DatabaseApplicationContextSnapshotStore : IApplicationContextSnapshotStore
    {
        #region Fields

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly RuntimeSettings _settings;
        private readonly ILogger<DatabaseApplicationContextSnapshotStore> _logger;
        private readonly ConcurrentDictionary<string, CacheEntry> _cache = new(StringComparer.OrdinalIgnoreCase);

        #endregion

        #region Ctor

        public DatabaseApplicationContextSnapshotStore(
            IServiceScopeFactory scopeFactory,
            IOptions<RuntimeSettings> settings,
            ILogger<DatabaseApplicationContextSnapshotStore> logger)
        {
            _scopeFactory = scopeFactory;
            _settings = settings.Value;
            _logger = logger;
        }

        #endregion

        #region API

        /// <summary>
        /// The snapshot this organization runs: its pinned version when it has a pin for the product, otherwise the
        /// product's active version, and that only for the organization that owns the product.
        /// </summary>
        public async Task<ApplicationContextSnapshotDto?> GetActiveSnapshot(long organizationId, long productId, CancellationToken ct)
        {
            if (productId <= 0 || productId > int.MaxValue) return null;
            if (organizationId <= 0 || organizationId > int.MaxValue) return null;

            var key = $"active:{organizationId}:{productId}";
            if (TryGetFromCache(key, out var cached)) return cached;

            using var scope = _scopeFactory.CreateScope();
            var repository = scope.ServiceProvider.GetRequiredService<IApplicationContextSnapshotRepository>();

            // 1. A pin decides, whoever owns the product.
            var pinned = await repository.GetPinned((int)organizationId, (int)productId);
            if (pinned is not null)
            {
                var pinnedDto = TryMap(pinned);
                if (pinnedDto is null) return null;
                // The pinned version is the one this organization runs, even after a newer publish has cleared
                // IsActive on its row; without this the runtime refuses it as "not active".
                pinnedDto.IsActive = true;
                SetCache(key, pinnedDto);
                return pinnedDto;
            }

            // 2. No pin: the active version, for the owning organization only.
            var row = await repository.GetActiveByProductId((int)productId);
            if (row is null) return null;

            var snapshot = TryMap(row);
            if (snapshot is null) return null;

            if (snapshot.OrganizationId != organizationId)
            {
                _logger.LogWarning(
                    "Active snapshot {SnapshotId} for product {ProductId} belongs to organization {OwnerOrganizationId}, and organization {OrganizationId} has no pin.",
                    snapshot.SnapshotId, productId, snapshot.OrganizationId, organizationId);
                return null;
            }

            SetCache(key, snapshot);
            SetCache($"id:{snapshot.SnapshotId}", snapshot);
            return snapshot;
        }

        public async Task<ApplicationContextSnapshotDto?> GetSnapshotById(string snapshotId, CancellationToken ct)
        {
            if (!int.TryParse(snapshotId, out var id) || id <= 0) return null;

            var key = $"id:{id}";
            if (TryGetFromCache(key, out var cached)) return cached;

            using var scope = _scopeFactory.CreateScope();
            var repository = scope.ServiceProvider.GetRequiredService<IApplicationContextSnapshotRepository>();

            var row = await repository.FindByIdAsync(id, ct);
            if (row is null) return null;

            var snapshot = TryMap(row);
            if (snapshot is null) return null;

            SetCache(key, snapshot);
            return snapshot;
        }

        #endregion

        #region Helpers

        private ApplicationContextSnapshotDto? TryMap(global::DoWhatta.Platform.Entities.ApplicationContextSnapshot row)
        {
            try
            {
                return PublishedSnapshotMapper.Map(row);
            }
            catch (System.Text.Json.JsonException ex)
            {
                _logger.LogError(ex, "Snapshot {SnapshotId} for product {ProductId} has an unreadable payload.", row.Id, row.ProductId);
                return null;
            }
        }

        private bool TryGetFromCache(string key, out ApplicationContextSnapshotDto? dto)
        {
            dto = null;
            if (!_cache.TryGetValue(key, out var entry)) return false;
            if (entry.ExpiresAtUtc <= DateTime.UtcNow)
            {
                _cache.TryRemove(key, out _);
                return false;
            }
            dto = entry.Value;
            return true;
        }

        private void SetCache(string key, ApplicationContextSnapshotDto dto)
        {
            var expires = DateTime.UtcNow.AddSeconds(Math.Max(5, _settings.SnapshotCacheSeconds));
            _cache[key] = new CacheEntry(dto, expires);
        }

        private sealed record CacheEntry(ApplicationContextSnapshotDto Value, DateTime ExpiresAtUtc);

        #endregion
    }
}
