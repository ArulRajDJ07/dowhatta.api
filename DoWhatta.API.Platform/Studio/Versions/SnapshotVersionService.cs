using DoWhatta.API.Data.Repositories.Interface;
using DoWhatta.API.Repositories.Interface;
using DoWhatta.API.Studio.Publishing.Models;
using DoWhatta.API.Studio.Publishing.Services;
using DoWhatta.Platform.Core.DependencyInjection;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Studio.Versions
{
    public sealed record SnapshotVersionResponse(int SnapshotId, int ProductId, int Version, bool IsActive, DateTimeOffset PublishedAt, List<int> PinnedOrganizationIds);

    public sealed record OrganizationPinResponse(int OrganizationId, int ProductId, int SnapshotId, int Version, DateTimeOffset? PinnedAt);

    /// <summary>
    /// Result of checking a stored version against its manifest. <see cref="Matches"/> is null when the version
    /// was published before manifests existed.
    /// </summary>
    public sealed record SnapshotVerifyResponse(int ProductId, int Version, bool HasManifest, string? StoredHash, string? ComputedHash, bool? Matches, SnapshotManifest? Manifest);

    public sealed class PinRequest
    {
        /// <summary>Published version number to pin the organization to.</summary>
        public int Version { get; set; }
    }

    public interface ISnapshotVersionService
    {
        Task<List<SnapshotVersionResponse>> ListVersions(int productId);
        Task<SnapshotVersionResponse> Activate(int productId, int version);
        Task<List<OrganizationPinResponse>> ListPins(int productId);
        Task<OrganizationPinResponse> Pin(int productId, int organizationId, int version);
        Task Unpin(int productId, int organizationId);
        Task<SnapshotVerifyResponse> Verify(int productId, int version);
    }

    /// <summary>
    /// Version management for published snapshots. The active version is what organizations without a pin get;
    /// a pin fixes one organization to one version. Missing products, versions, organizations or pins throw
    /// <see cref="KeyNotFoundException"/> (404).
    /// </summary>
    public sealed class SnapshotVersionService(
        IApplicationContextSnapshotRepository snapshots,
        IOrganizationSnapshotPinRepository pins,
        IOrganizationRepository organizations) : ISnapshotVersionService, IscopedService
    {
        public async Task<List<SnapshotVersionResponse>> ListVersions(int productId)
        {
            var versions = await snapshots.ListVersions(productId);
            var pinned = (await pins.ListByProduct(productId)).ToLookup(p => p.SnapshotId, p => p.OrganizationId);
            return versions.Select(v => new SnapshotVersionResponse(v.Id, v.ProductId, v.Version, v.IsActive, v.PublishedAt, pinned[v.Id].ToList())).ToList();
        }

        public async Task<SnapshotVersionResponse> Activate(int productId, int version)
        {
            _ = await snapshots.GetByVersion(productId, version)
                ?? throw new KeyNotFoundException($"Product {productId} has no published version {version}.");
            await snapshots.Activate(productId, version);
            return (await ListVersions(productId)).Single(v => v.Version == version);
        }

        public async Task<List<OrganizationPinResponse>> ListPins(int productId)
        {
            var versionById = (await snapshots.ListVersions(productId)).ToDictionary(v => v.Id, v => v.Version);
            return (await pins.ListByProduct(productId))
                .Select(p => new OrganizationPinResponse(p.OrganizationId, p.ProductId, p.SnapshotId, versionById.GetValueOrDefault(p.SnapshotId), p.ModifiedAt ?? p.CreatedAt))
                .ToList();
        }

        public async Task<OrganizationPinResponse> Pin(int productId, int organizationId, int version)
        {
            var snapshot = await snapshots.GetByVersion(productId, version)
                ?? throw new KeyNotFoundException($"Product {productId} has no published version {version}.");
            _ = await organizations.FindByIdAsync(organizationId)
                ?? throw new KeyNotFoundException($"Organization {organizationId} not found.");

            var pin = await pins.Get(organizationId, productId);
            if (pin is null)
            {
                pin = await pins.AddAsync(new OrganizationSnapshotPin
                {
                    OrganizationId = organizationId,
                    ProductId = productId,
                    SnapshotId = snapshot.Id,
                    CreatedAt = DateTimeOffset.UtcNow
                });
            }
            else
            {
                pin.SnapshotId = snapshot.Id;
                pin = await pins.UpdateAsync(pin);
            }

            return new OrganizationPinResponse(organizationId, productId, snapshot.Id, snapshot.Version, pin.ModifiedAt ?? pin.CreatedAt);
        }

        public async Task Unpin(int productId, int organizationId)
        {
            var pin = await pins.Get(organizationId, productId)
                ?? throw new KeyNotFoundException($"Organization {organizationId} is not pinned on product {productId}.");
            await pins.Remove(pin);
        }

        public async Task<SnapshotVerifyResponse> Verify(int productId, int version)
        {
            var snapshot = await snapshots.GetByVersion(productId, version)
                ?? throw new KeyNotFoundException($"Product {productId} has no published version {version}.");
            var manifest = SnapshotHasher.ReadManifest(snapshot.PayloadJson);
            var computed = SnapshotHasher.ComputeHash(snapshot.PayloadJson);
            return new SnapshotVerifyResponse(productId, version, manifest is not null, manifest?.ContentHash, computed,
                manifest is null ? null : string.Equals(manifest.ContentHash, computed, StringComparison.Ordinal), manifest);
        }
    }
}
