namespace DoWhatta.Platform.Entities
{
    /// <summary>
    /// One proposed change inside an <see cref="AiDraft"/>, such as a new field or a menu item. Items refer to rows
    /// the same draft adds by <see cref="Ref"/> (e.g. a field's section is "section:photos"), and to existing rows by id.
    /// </summary>
    public class AiDraftItem : BaseEntity
    {
        public int AiDraftId { get; set; }

        /// <summary>Order of apply: an item may only refer to refs of earlier items.</summary>
        public int Sequence { get; set; }

        public AiDraftItemKind Kind { get; set; }

        /// <summary>Draft-local name of the row this item adds, e.g. "page:site-photos". Null for items that change a row.</summary>
        public string? Ref { get; set; }

        /// <summary>The proposal for this kind, as JSON (see the proposal records in the Platform API).</summary>
        public string PayloadJson { get; set; } = "{}";

        /// <summary>Why the model proposed it, shown to the reviewer.</summary>
        public string? Rationale { get; set; }

        public AiDraftItemStatus Status { get; set; } = AiDraftItemStatus.Proposed;

        /// <summary>Id of the row the item created or changed once applied.</summary>
        public int? AppliedRowId { get; set; }

        public string? Error { get; set; }

        public AiDraft Draft { get; set; } = default!;
    }

    public enum AiDraftItemKind
    {
        AddPage = 1,
        AddSection = 2,
        AddField = 3,
        AddMenuItem = 4,
        SetSaveConfig = 5,
        SetWorkflow = 6,
        /// <summary>A new column. Never applied by a draft: a person enters it in the code builder.</summary>
        AddEntityProperty = 7,
        /// <summary>A new feature (a group of pages). Pages, menus and role access refer to it by ref.</summary>
        AddFeature = 8,
        /// <summary>Lets an existing role open a feature, or one page of it.</summary>
        GrantRoleAccess = 9
    }

    public enum AiDraftItemStatus
    {
        Proposed = 1,
        Applied = 2,
        /// <summary>The reviewer removed it before approving.</summary>
        Removed = 3,
        /// <summary>A new column: waiting for a person to enter it in the code builder.</summary>
        NeedsCodeBuilder = 4
    }
}
