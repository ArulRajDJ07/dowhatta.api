using System;

namespace DoWhatta.API.Studio.Publishing.Models
{
    public class PublishApplicationContextResponse
    {
        public int SnapshotId { get; set; }
        public int ProductId { get; set; }
        public int Version { get; set; }
        public DateTimeOffset PublishedAt { get; set; }
    }
}
