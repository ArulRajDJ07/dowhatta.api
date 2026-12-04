using System.Collections.Concurrent;
using System.Text.Json;
using DoWhatta.Platform.Core.Runtime.Abstractions;
using DoWhatta.Platform.Core.Runtime.Settings;
using DoWhatta.Platform.DTO.Runtime.Models;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace DoWhatta.Platform.Core.Runtime.Stores
{
    public sealed class ApplicationContextSnapshotStore : IApplicationContextSnapshotStore
    {
        #region Fields

        private readonly RuntimeSettings _settings;
        private readonly IHostEnvironment _env;
        private readonly ConcurrentDictionary<string, CacheEntry> _cache = new(StringComparer.OrdinalIgnoreCase);

        #endregion

        #region Ctor

        public ApplicationContextSnapshotStore(IOptions<RuntimeSettings> settings, IHostEnvironment env)
        {
            _settings = settings.Value;
            _env = env;
        }

        #endregion

        #region API

        public async Task<ApplicationContextSnapshotDto?> GetActiveSnapshot(long organizationId, long productId, CancellationToken ct)
        {
            var key = $"active:{organizationId}:{productId}";
            if (TryGetFromCache(key, out var cached)) return cached;

            var folder = ResolveSnapshotFolder();
            if (!Directory.Exists(folder)) return null;

            var files = Directory.GetFiles(folder, "*.json", SearchOption.TopDirectoryOnly);

            ApplicationContextSnapshotDto? active = null;
            foreach (var file in files)
            {
                var dto = await ReadSnapshot(file, ct);
                if (dto is null) continue;
                if (!dto.IsActive) continue;
                if (dto.OrganizationId != organizationId) continue;
                if (dto.ProductId != productId) continue;

                if (active is null || dto.PublishedAtUtc > active.PublishedAtUtc)
                    active = dto;
            }

            if (active is null) return null;

            SetCache(key, active);
            SetCache($"id:{active.SnapshotId}", active);
            return active;
        }

        public async Task<ApplicationContextSnapshotDto?> GetSnapshotById(string snapshotId, CancellationToken ct)
        {
            var key = $"id:{snapshotId}";
            if (TryGetFromCache(key, out var cached)) return cached;

            var folder = ResolveSnapshotFolder();
            if (!Directory.Exists(folder)) return null;

            foreach (var file in Directory.GetFiles(folder, "*.json", SearchOption.TopDirectoryOnly))
            {
                var dto = await ReadSnapshot(file, ct);
                if (dto is null) continue;
                if (!snapshotId.Equals(dto.SnapshotId, StringComparison.OrdinalIgnoreCase)) continue;

                SetCache(key, dto);
                return dto;
            }

            return null;
        }

        #endregion

        #region Helpers

        private string ResolveSnapshotFolder()
        {
            if (Path.IsPathRooted(_settings.SnapshotFolder)) return _settings.SnapshotFolder;
            return Path.Combine(_env.ContentRootPath, _settings.SnapshotFolder);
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
            return dto is not null;
        }

        private void SetCache(string key, ApplicationContextSnapshotDto dto)
        {
            var expires = DateTime.UtcNow.AddSeconds(Math.Max(5, _settings.SnapshotCacheSeconds));
            _cache[key] = new CacheEntry(dto, expires);
        }

        private static async Task<ApplicationContextSnapshotDto?> ReadSnapshot(string file, CancellationToken ct)
        {
            await using var fs = File.OpenRead(file);
            return await JsonSerializer.DeserializeAsync<ApplicationContextSnapshotDto>(fs, cancellationToken: ct);
        }

        private sealed record CacheEntry(ApplicationContextSnapshotDto Value, DateTime ExpiresAtUtc);

        #endregion
    }
}
