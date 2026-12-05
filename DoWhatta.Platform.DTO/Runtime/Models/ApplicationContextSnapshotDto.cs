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

        [JsonPropertyName("landingRoute")] public string? LandingRoute { get; set; }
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

        [JsonPropertyName("pages")] public List<PageDto> Pages { get; set; } = new();
    }

    public sealed class PageDto
    {
        [JsonPropertyName("pageId")] public long PageId { get; set; }
        [JsonPropertyName("key")] public string Key { get; set; } = default!;
        [JsonPropertyName("name")] public string Name { get; set; } = default!;
        [JsonPropertyName("route")] public string Route { get; set; } = default!;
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
        [JsonPropertyName("name")] public string Name { get; set; } = default!;
        [JsonPropertyName("icon")] public string? Icon { get; set; }
        [JsonPropertyName("route")] public string? Route { get; set; }
        [JsonPropertyName("featureKey")] public string? FeatureKey { get; set; }
        [JsonPropertyName("pageKey")] public string? PageKey { get; set; }
        [JsonPropertyName("displayOrder")] public int DisplayOrder { get; set; }
        [JsonPropertyName("isVisible")] public bool IsVisible { get; set; } = true;
    }

    public sealed class RoleDto
    {
        [JsonPropertyName("roleKey")] public string RoleKey { get; set; } = default!;
        [JsonPropertyName("name")] public string Name { get; set; } = default!;
        [JsonPropertyName("permissions")] public List<string> Permissions { get; set; } = new();
    }
}
