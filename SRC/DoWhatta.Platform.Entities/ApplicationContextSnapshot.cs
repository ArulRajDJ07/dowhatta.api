using System;

namespace DoWhatta.Platform.Entities
{
    public class ApplicationContextSnapshot : BaseEntity
    {
        public int ProductId { get; set; }

        public int Version { get; set; }

        public bool IsActive { get; set; }

        public DateTimeOffset PublishedAt { get; set; }

        public string PayloadJson { get; set; } = string.Empty;
    }
}
