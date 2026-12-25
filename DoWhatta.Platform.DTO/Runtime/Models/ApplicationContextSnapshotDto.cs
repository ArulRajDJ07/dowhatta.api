using System.Text.Json.Serialization;

namespace DoWhatta.Platform.DTO.Runtime.Models
{
    public sealed class ApplicationContextSnapshotDto
    {
        [JsonPropertyName("snapshotId")] public string SnapshotId { get; set; } = Guid.NewGuid().ToString("N");
        [JsonPropertyName("version")] public string Version { get; set; } = "1.0.0";
        [JsonPropertyName("publishedAtUtc")] public DateTime PublishedAtUtc { get; set; } = DateTime.UtcNow;

        [JsonPropertyName("organizationId")] public long OrganizationId { get; set; }
        [JsonPropertyName("productId")] public long ProductId { get; set; }
        [JsonPropertyName("productName")] public string? ProductName { get; set; }
        [JsonPropertyName("productCode")] public string? ProductCode { get; set; }
        [JsonPropertyName("productShortCode")] public string? ProductShortCode { get; set; }

        [JsonPropertyName("isActive")] public bool IsActive { get; set; }
        [JsonPropertyName("isImmutable")] public bool IsImmutable { get; set; } = true;

        [JsonPropertyName("routingPolicy")] public RoutingPolicyDto RoutingPolicy { get; set; } = new();
        [JsonPropertyName("features")] public List<FeatureDto> Features { get; set; } = new();
        [JsonPropertyName("navigation")] public NavigationModelDto Navigation { get; set; } = new();
        [JsonPropertyName("roles")] public List<RoleDto> Roles { get; set; } = new();
        [JsonPropertyName("entities")] public List<EntityDto> Entities { get; set; } = new();

        [JsonPropertyName("landingRoute")] public string? LandingRoute { get; set; }

        /// <summary>
        /// Product-wide settings for the shell, from the "app" object of Product.WorkflowJson, e.g. {"footerLabels": false}.
        /// Keys are the product's own; a reader uses what it knows and ignores the rest. Absent (null) when the product sets none,
        /// and on snapshots published before this existed.
        /// </summary>
        [JsonPropertyName("appSettings"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public Dictionary<string, System.Text.Json.JsonElement>? AppSettings { get; set; }
    }

    public sealed class RoutingPolicyDto
    {
        [JsonPropertyName("mutationAllowed")] public bool MutationAllowed { get; set; } = false;
        [JsonPropertyName("authorizationMode")] public string AuthorizationMode { get; set; } = "SnapshotOnly";
        [JsonPropertyName("navigationMode")] public string NavigationMode { get; set; } = "Declared";
        [JsonPropertyName("featureActivation")] public string FeatureActivation { get; set; } = "Explicit";
    }

    public sealed class FeatureDto
    {
        [JsonPropertyName("featureId")] public long FeatureId { get; set; }
        [JsonPropertyName("key")] public string Key { get; set; } = default!;
        [JsonPropertyName("name")] public string Name { get; set; } = default!;
        [JsonPropertyName("isEnabled")] public bool IsEnabled { get; set; } = true;
        /// <summary>Roles given the whole feature. Empty: no role is attached at feature level.</summary>
        [JsonPropertyName("allowedRoles")] public List<string> AllowedRoles { get; set; } = new();

        [JsonPropertyName("pages")] public List<PageDto> Pages { get; set; } = new();
    }

    public sealed class PageDto
    {
        [JsonPropertyName("pageId")] public long PageId { get; set; }
        [JsonPropertyName("key")] public string Key { get; set; } = default!;
        [JsonPropertyName("name")] public string Name { get; set; } = default!;
        [JsonPropertyName("route")] public string Route { get; set; } = default!;
        /// <summary>Roles that may open the page, directly or through its feature. Empty: open to every signed-in user.</summary>
        [JsonPropertyName("allowedRoles")] public List<string> AllowedRoles { get; set; } = new();
        /// <summary>Route parameter names when <see cref="Route"/> has placeholders such as "tasks/{id}"; absent otherwise.</summary>
        [JsonPropertyName("routeParams"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public List<string>? RouteParams { get; set; }
        /// <summary>Page-level FeaturePage.SaveConfigJson, passed through as a JSON string. Absent on older snapshots.</summary>
        [JsonPropertyName("saveConfigJson")] public string? SaveConfigJson { get; set; }
        /// <summary>Page-level FeaturePage.WorkflowJson (OnSave events, routeRules), passed through as a JSON string.</summary>
        [JsonPropertyName("workflowJson")] public string? WorkflowJson { get; set; }
        [JsonPropertyName("sections")] public List<SectionDto> Sections { get; set; } = new();
    }

    public sealed class SectionDto
    {
        [JsonPropertyName("sectionId")] public long SectionId { get; set; }
        [JsonPropertyName("name")] public string? Name { get; set; }
        [JsonPropertyName("entityName")] public string? EntityName { get; set; }
        [JsonPropertyName("description")] public string? Description { get; set; }
        [JsonPropertyName("displayOrder")] public int DisplayOrder { get; set; }
        [JsonPropertyName("isVisible")] public bool IsVisible { get; set; } = true;
        [JsonPropertyName("layoutTemplate")] public int? LayoutTemplate { get; set; }
        /// <summary>Stored SaveConfigJson, passed through as a JSON string.</summary>
        [JsonPropertyName("saveConfigJson")] public string? SaveConfigJson { get; set; }
        /// <summary>Stored WorkflowJson, passed through as a JSON string.</summary>
        [JsonPropertyName("workflowJson")] public string? WorkflowJson { get; set; }
        [JsonPropertyName("fields")] public List<FieldDto> Fields { get; set; } = new();
    }

    public sealed class FieldDto
    {
        [JsonPropertyName("fieldId")] public long FieldId { get; set; }
        [JsonPropertyName("name")] public string? Name { get; set; }
        [JsonPropertyName("entityFieldName")] public string? EntityFieldName { get; set; }
        /// <summary>PageFieldType name, e.g. "TextBox" or "Dropdown".</summary>
        [JsonPropertyName("fieldType")] public string? FieldType { get; set; }
        [JsonPropertyName("placeholder")] public string? Placeholder { get; set; }
        [JsonPropertyName("tooltip")] public string? Tooltip { get; set; }
        [JsonPropertyName("value")] public string? Value { get; set; }
        [JsonPropertyName("displayOrder")] public int DisplayOrder { get; set; }
        [JsonPropertyName("row")] public int? Row { get; set; }
        [JsonPropertyName("width")] public int? Width { get; set; }
        [JsonPropertyName("isRequired")] public bool IsRequired { get; set; }
        [JsonPropertyName("isVisible")] public bool IsVisible { get; set; } = true;
        [JsonPropertyName("isReadOnly")] public bool IsReadOnly { get; set; }
        [JsonPropertyName("isActive")] public bool IsActive { get; set; }
        [JsonPropertyName("cssClass")] public string? CssClass { get; set; }
        [JsonPropertyName("style")] public string? Style { get; set; }
        [JsonPropertyName("optionsJson")] public string? OptionsJson { get; set; }
        [JsonPropertyName("validationRulesJson")] public string? ValidationRulesJson { get; set; }
        [JsonPropertyName("renderConditionExpression")] public string? RenderConditionExpression { get; set; }

        /// <summary>
        /// Fixed choices read from <see cref="OptionsJson"/> when it is a list (["A","B"] or [{"value":..,"text":..}]),
        /// so shells need not parse it. Left out when the field has no fixed choices.
        /// </summary>
        [JsonPropertyName("options")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<FieldOptionDto>? Options { get; set; }

        /// <summary>
        /// Where to load the choices from, read from <see cref="OptionsJson"/> when it is an object such as
        /// {"lookup":"apartments"} or {"url":"/api/product/lookups/apartments"}. Left out when the choices are fixed.
        /// </summary>
        [JsonPropertyName("optionsSource")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public FieldOptionsSourceDto? OptionsSource { get; set; }
    }

    public sealed class FieldOptionDto
    {
        [JsonPropertyName("value")] public string Value { get; set; } = default!;
        [JsonPropertyName("text")] public string Text { get; set; } = default!;
        /// <summary>Optional second line under the choice (choice screens, e.g. "Driving license required").</summary>
        [JsonPropertyName("description"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Description { get; set; }
        /// <summary>Optional icon class, e.g. "fas fa-motorcycle".</summary>
        [JsonPropertyName("icon"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Icon { get; set; }
        /// <summary>True when picking this choice asks the user to type their own value ("Other").</summary>
        [JsonPropertyName("freeText"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public bool? FreeText { get; set; }
        /// <summary>Placeholder of that typed value.</summary>
        [JsonPropertyName("placeholder"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Placeholder { get; set; }
    }

    public sealed class FieldOptionsSourceDto
    {
        /// <summary>Lookup name, e.g. "apartments", when the source is a Product API lookup.</summary>
        [JsonPropertyName("lookup")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Lookup { get; set; }
        /// <summary>GET endpoint that returns the choices, relative to the Product API.</summary>
        [JsonPropertyName("url")] public string Url { get; set; } = default!;
        [JsonPropertyName("valueField")] public string ValueField { get; set; } = "value";
        [JsonPropertyName("textField")] public string TextField { get; set; } = "text";
    }

    public sealed class NavigationModelDto
    {
        [JsonPropertyName("items")] public List<NavigationItemDto> Items { get; set; } = new();
    }

    public sealed class NavigationItemDto
    {
        [JsonPropertyName("id")] public long Id { get; set; }
        [JsonPropertyName("parentId")] public long? ParentId { get; set; }
        [JsonPropertyName("type")] public string Type { get; set; } = "Menu";
        /// <summary>"Portal", "Mobile" or "Studio". Null in snapshots published before this field existed.</summary>
        [JsonPropertyName("platform")] public string? Platform { get; set; }
        [JsonPropertyName("name")] public string Name { get; set; } = default!;
        [JsonPropertyName("icon")] public string? Icon { get; set; }
        [JsonPropertyName("route")] public string? Route { get; set; }
        [JsonPropertyName("featureKey")] public string? FeatureKey { get; set; }
        [JsonPropertyName("pageKey")] public string? PageKey { get; set; }
        [JsonPropertyName("displayOrder")] public int DisplayOrder { get; set; }
        [JsonPropertyName("isVisible")] public bool IsVisible { get; set; } = true;
    }

    public sealed class EntityDto
    {
        [JsonPropertyName("entityId")] public long EntityId { get; set; }
        [JsonPropertyName("name")] public string Name { get; set; } = default!;
        [JsonPropertyName("tableName")] public string? TableName { get; set; }
        [JsonPropertyName("databaseMarker")] public string? DatabaseMarker { get; set; }
        [JsonPropertyName("primaryKey")] public string? PrimaryKey { get; set; }
        [JsonPropertyName("featureKey")] public string? FeatureKey { get; set; }
        [JsonPropertyName("pageKey")] public string? PageKey { get; set; }
        [JsonPropertyName("sectionId")] public long? SectionId { get; set; }
        [JsonPropertyName("properties")] public List<EntityPropertyDto> Properties { get; set; } = new();
    }

    public sealed class EntityPropertyDto
    {
        [JsonPropertyName("propertyId")] public long PropertyId { get; set; }
        [JsonPropertyName("name")] public string Name { get; set; } = default!;
        [JsonPropertyName("type")] public string? Type { get; set; }
        [JsonPropertyName("isRequired")] public bool IsRequired { get; set; }
        [JsonPropertyName("maxLength")] public int? MaxLength { get; set; }
        [JsonPropertyName("foreignKeyEntity")] public string? ForeignKeyEntity { get; set; }
        [JsonPropertyName("navigationProperty")] public string? NavigationProperty { get; set; }
    }

    public sealed class RoleDto
    {
        [JsonPropertyName("roleKey")] public string RoleKey { get; set; } = default!;
        [JsonPropertyName("name")] public string Name { get; set; } = default!;
        [JsonPropertyName("permissions")] public List<string> Permissions { get; set; } = new();
        /// <summary>
        /// Where a user holding this role starts (their home page), from the product's WorkflowJson
        /// "roleLandingRoutes". Null: the product landing route applies.
        /// </summary>
        [JsonPropertyName("landingRoute")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? LandingRoute { get; set; }
    }
}
