using System.Text.Json.Serialization;

namespace DoWhatta.Platform.DTO.Runtime.Models
{
    public sealed class ApplicationRuntimeContextDto
    {
        [JsonPropertyName("organizationContext")] public OrganizationContextDto OrganizationContext { get; set; } = new();
        [JsonPropertyName("productContext")] public ProductContextDto ProductContext { get; set; } = new();
        [JsonPropertyName("userContext")] public UserContextDto UserContext { get; set; } = new();

        [JsonPropertyName("featureSet")] public FeatureSetDto FeatureSet { get; set; } = new();
        [JsonPropertyName("permissionModel")] public PermissionModelDto PermissionModel { get; set; } = new();
        [JsonPropertyName("navigationModel")] public NavigationModelDto NavigationModel { get; set; } = new();

        [JsonPropertyName("applicationState")] public ApplicationStateDto ApplicationState { get; set; } = new();
        [JsonPropertyName("routingPolicy")] public RoutingPolicyDto RoutingPolicy { get; set; } = new();

        [JsonPropertyName("snapshotId")] public string SnapshotId { get; set; } = default!;
        [JsonPropertyName("snapshotVersion")] public string SnapshotVersion { get; set; } = default!;
    }

    public sealed class OrganizationContextDto
    {
        [JsonPropertyName("organizationId")] public long OrganizationId { get; set; }
        [JsonPropertyName("name")] public string? Name { get; set; }
    }

    public sealed class ProductContextDto
    {
        [JsonPropertyName("productId")] public long ProductId { get; set; }
        [JsonPropertyName("name")] public string? Name { get; set; }
        [JsonPropertyName("code")] public string? Code { get; set; }
        [JsonPropertyName("shortCode")] public string? ShortCode { get; set; }
    }

    public sealed class UserContextDto
    {
        [JsonPropertyName("userId")] public string UserId { get; set; } = default!;
        [JsonPropertyName("displayName")] public string? DisplayName { get; set; }
        [JsonPropertyName("roleKeys")] public List<string> RoleKeys { get; set; } = new();
    }

    public sealed class FeatureSetDto
    {
        [JsonPropertyName("enabledFeatureKeys")] public List<string> EnabledFeatureKeys { get; set; } = new();
    }

    public sealed class PermissionModelDto
    {
        [JsonPropertyName("permissions")] public HashSet<string> Permissions { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    }

    public sealed class ApplicationStateDto
    {
        [JsonPropertyName("landingRoute")] public string LandingRoute { get; set; } = "/";
    }
}
