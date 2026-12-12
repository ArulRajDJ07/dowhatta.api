using System;
using DoWhatta.API.Studio.Publishing.Validation;

namespace DoWhatta.API.Studio.Publishing.Models
{
    public class PublishApplicationContextResponse
    {
        public int SnapshotId { get; set; }
        public int ProductId { get; set; }
        public int Version { get; set; }
        public DateTimeOffset PublishedAt { get; set; }

        /// <summary>Non-blocking validation findings for the published version.</summary>
        public List<PublishIssue> Warnings { get; set; } = new();

        /// <summary>The manifest stored with this version.</summary>
        public SnapshotManifest? Manifest { get; set; }
    }
}
