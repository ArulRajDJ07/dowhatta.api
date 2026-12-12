namespace DoWhatta.API.Studio.Publishing.Models
{
    /// <summary>
    /// Describes one published snapshot: which version it is, what it was built on, what it needs from the runtime,
    /// and a hash of its content so a copy can be checked. Stored inside the payload as "manifest".
    /// </summary>
    public sealed class SnapshotManifest
    {
        /// <summary>Shape of this manifest. Raise it when a field changes meaning.</summary>
        public int FormatVersion { get; set; } = 1;

        public int ProductId { get; set; }

        public int Version { get; set; }

        /// <summary>Version that was active when this one was published; null for the first publish.</summary>
        public int? BaseVersion { get; set; }

        /// <summary>"sha256:" and the hex SHA-256 of the payload without its manifest. See <see cref="Services.SnapshotHasher"/>.</summary>
        public string ContentHash { get; set; } = string.Empty;

        /// <summary>Oldest runtime version that can run this snapshot (Publishing:MinRuntimeVersion).</summary>
        public string MinRuntimeVersion { get; set; } = "1.0";

        public DateTimeOffset PublishedAt { get; set; }

        /// <summary>User who published, when known.</summary>
        public int? PublishedBy { get; set; }

        /// <summary>Approved drafts whose changes are first published in this version.</summary>
        public List<int> DraftIds { get; set; } = new();

        /// <summary>Row counts per part of the payload, e.g. "fields": 127.</summary>
        public Dictionary<string, int> Counts { get; set; } = new();
    }
}
