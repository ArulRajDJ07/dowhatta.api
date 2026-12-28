using System.Text.Json;
using System.Text.Json.Serialization;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Studio.AiBuilder
{
    // What each kind of draft item proposes. Stored as AiDraftItem.PayloadJson (camelCase). An item refers to a row
    // the same draft adds through its Ref (PageRef, SectionRef, Ref), and to an existing row through its id.

    /// <summary>
    /// A new feature. <see cref="DefaultPageRef"/> names the page (a later item) that opens first; without it the
    /// feature's first page by display order is used when the draft is applied.
    /// </summary>
    public sealed record FeatureProposal(
        string Name, string Code, string? Menu, string? Description, string? FeatureType, string? DefaultRoute,
        string? DefaultPageRef, int DisplayOrder, bool HasFeatureMenu);

    /// <summary>A new page in an existing feature (FeatureId) or in a feature this draft adds (FeatureRef).</summary>
    public sealed record PageProposal(
        int? FeatureId, string Title, string Slug, string EntityName, string? Description, bool ShowInMenu, int DisplayOrder,
        string? FeatureRef = null);

    /// <summary>A new section on an existing page (PageId) or on a page this draft adds (PageRef).</summary>
    public sealed record SectionProposal(int? PageId, string? PageRef, string Title, string EntityName, string? Description, int DisplayOrder, int? LayoutTemplate);

    /// <summary>A new field. FieldType is a PageFieldType name, e.g. "ImageUpload".</summary>
    public sealed record FieldProposal(
        int? SectionId, string? SectionRef, string Label, string EntityFieldName, string FieldType, bool IsRequired,
        string? Placeholder, string? Tooltip, string? OptionsJson, string? ValidationRulesJson, int DisplayOrder, int? Width);

    /// <summary>
    /// A new menu item. Platform is "Portal" or "Mobile". Type is "Menu" (default, opens a page) or "Category" (a group of menus).
    /// The parent is an existing menu (ParentId) or a category this draft adds (ParentRef).
    /// </summary>
    public sealed record MenuItemProposal(
        string Name, string? Route, string Platform, int? ParentId, int? FeatureId, int? PageId, string? PageRef, string? Icon, int DisplayOrder,
        string? ParentRef = null, string? FeatureRef = null, string? Type = null);

    /// <summary>
    /// Lets the existing role with this RoleKey open a feature (FeatureId or FeatureRef), or only one page of it
    /// (PageId or PageRef). CanEdit also grants the edit permission.
    /// </summary>
    public sealed record RoleAccessProposal(string RoleKey, int? FeatureId, string? FeatureRef, int? PageId, string? PageRef, bool CanEdit);

    /// <summary>Replaces a section's SaveConfigJson.</summary>
    public sealed record SaveConfigProposal(int? SectionId, string? SectionRef, string SaveConfigJson);

    /// <summary>Replaces the WorkflowJson of a feature, page or section. Target is "feature", "page" or "section".</summary>
    public sealed record WorkflowProposal(string Target, int? Id, string? Ref, string WorkflowJson);

    /// <summary>
    /// A new column on an existing entity. Never applied by the draft: approving marks it NeedsCodeBuilder,
    /// and a person enters it in the code builder, which generates the code and the migration.
    /// </summary>
    public sealed record EntityPropertyProposal(string EntityName, string PropertyName, string PropertyType, bool IsRequired, int? MaxLength);

    /// <summary>One item as the API takes it, for drafts written by hand.</summary>
    public sealed class DraftItemInput
    {
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public AiDraftItemKind Kind { get; set; }
        public string? Ref { get; set; }
        public string? Rationale { get; set; }
        /// <summary>The proposal for <see cref="Kind"/>, e.g. a <see cref="FieldProposal"/>.</summary>
        public JsonElement Payload { get; set; }
    }

    public static class DraftJson
    {
        public static readonly JsonSerializerOptions Options = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.Never
        };

        /// <summary>Re-writes a proposal in its stored shape; throws <see cref="JsonException"/> when it does not fit the kind.</summary>
        public static string Normalize(AiDraftItemKind kind, JsonElement payload) => kind switch
        {
            AiDraftItemKind.AddFeature => Roundtrip<FeatureProposal>(payload),
            AiDraftItemKind.GrantRoleAccess => Roundtrip<RoleAccessProposal>(payload),
            AiDraftItemKind.AddPage => Roundtrip<PageProposal>(payload),
            AiDraftItemKind.AddSection => Roundtrip<SectionProposal>(payload),
            AiDraftItemKind.AddField => Roundtrip<FieldProposal>(payload),
            AiDraftItemKind.AddMenuItem => Roundtrip<MenuItemProposal>(payload),
            AiDraftItemKind.SetSaveConfig => Roundtrip<SaveConfigProposal>(payload),
            AiDraftItemKind.SetWorkflow => Roundtrip<WorkflowProposal>(payload),
            AiDraftItemKind.AddEntityProperty => Roundtrip<EntityPropertyProposal>(payload),
            _ => throw new JsonException($"Unknown item kind {kind}.")
        };

        public static T Read<T>(string json) =>
            JsonSerializer.Deserialize<T>(json, Options) ?? throw new JsonException("Empty proposal.");

        private static string Roundtrip<T>(JsonElement payload) =>
            JsonSerializer.Serialize(payload.Deserialize<T>(Options) ?? throw new JsonException("Empty proposal."), Options);
    }
}
