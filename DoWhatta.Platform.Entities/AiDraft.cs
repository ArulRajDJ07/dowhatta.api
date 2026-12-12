namespace DoWhatta.Platform.Entities
{
    /// <summary>
    /// A proposed change to a product's metadata, written by the AI builder or by hand, and reviewed in Studio.
    /// Nothing reaches the product's pages, sections, fields or menus until a person approves the draft; approving
    /// applies its items in one transaction. The next publish lists the draft in the snapshot manifest.
    /// </summary>
    public class AiDraft : BaseEntity
    {
        public int ProductId { get; set; }

        /// <summary>Organization of the person who asked, when the token carries one.</summary>
        public int? OrganizationId { get; set; }

        /// <summary>What the person asked for, in their words.</summary>
        public string Ask { get; set; } = string.Empty;

        public AiDraftStatus Status { get; set; } = AiDraftStatus.Generating;

        /// <summary>Active published version when the draft was made. Approve re-validates against current metadata.</summary>
        public int? BaseVersion { get; set; }

        /// <summary>Short summary of the proposal, from the model or the person.</summary>
        public string? Summary { get; set; }

        /// <summary>Model that wrote the draft; null for a draft made by hand.</summary>
        public string? Model { get; set; }

        public int InputTokens { get; set; }
        public int OutputTokens { get; set; }
        public int CacheReadTokens { get; set; }
        public int CacheWriteTokens { get; set; }

        /// <summary>Times validation problems were sent back to the model to fix.</summary>
        public int FixRounds { get; set; }

        /// <summary>Last preview validation of the draft (new errors and warnings it would add), as JSON.</summary>
        public string? ValidationJson { get; set; }

        /// <summary>Why generation or apply failed.</summary>
        public string? Error { get; set; }

        public int? RequestedBy { get; set; }
        public int? ReviewedBy { get; set; }
        public DateTimeOffset? ReviewedAt { get; set; }
        public string? ReviewNote { get; set; }
        public DateTimeOffset? AppliedAt { get; set; }

        /// <summary>Published version that first included this draft's changes.</summary>
        public int? PublishedVersion { get; set; }

        public ICollection<AiDraftItem> Items { get; set; } = new List<AiDraftItem>();
    }

    public enum AiDraftStatus
    {
        /// <summary>The model is still writing it.</summary>
        Generating = 1,
        /// <summary>Ready for review.</summary>
        Proposed = 2,
        /// <summary>Approved and written to the product's metadata.</summary>
        Applied = 3,
        Rejected = 4,
        /// <summary>Generation failed; see <see cref="AiDraft.Error"/>.</summary>
        Failed = 5
    }
}
