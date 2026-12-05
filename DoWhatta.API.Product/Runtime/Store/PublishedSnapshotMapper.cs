using System.Text.Json;
using System.Text.Json.Serialization;
using DoWhatta.Platform.DTO.Runtime.Models;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Product.Runtime.Store
{
    /// <summary>
    /// Reads an <see cref="ApplicationContextSnapshot"/> row, as Studio publishes it, into the runtime
    /// <see cref="ApplicationContextSnapshotDto"/>. Read-only: the stored PayloadJson is not changed.
    /// </summary>
    /// <remarks>
    /// Two payload shapes are accepted:
    /// <list type="bullet">
    /// <item>the Studio publish payload (product, features, pages, sections, fields, navigation list, entities, entityProperties), mapped here;</item>
    /// <item>the runtime format itself (has <c>routingPolicy</c>), deserialized as is.</item>
    /// </list>
    /// The publish payload carries no roles, so <see cref="ApplicationContextSnapshotDto.Roles"/> stays empty and the
    /// routing policy keeps its runtime defaults.
    /// </remarks>
    public static class PublishedSnapshotMapper
    {
        #region Fields

        private static readonly JsonSerializerOptions ReadOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            Converters = { new JsonStringEnumConverter() }
        };

        #endregion

        #region Map

        public static ApplicationContextSnapshotDto? Map(ApplicationContextSnapshot row)
        {
            if (row is null || string.IsNullOrWhiteSpace(row.PayloadJson)) return null;

            using var doc = JsonDocument.Parse(row.PayloadJson);
            if (doc.RootElement.ValueKind != JsonValueKind.Object) return null;

            var dto = IsRuntimeFormat(doc.RootElement)
                ? doc.RootElement.Deserialize<ApplicationContextSnapshotDto>(ReadOptions)
                : MapPublishPayload(doc.RootElement.Deserialize<PublishedSnapshotPayload>(ReadOptions));

            if (dto is null) return null;

            // The row is the source of truth for identity and activation.
            dto.SnapshotId = row.Id.ToString();
            dto.ProductId = row.ProductId;
            dto.IsActive = row.IsActive;
            dto.PublishedAtUtc = row.PublishedAt.UtcDateTime;
            if (!IsRuntimeFormat(doc.RootElement)) dto.Version = row.Version.ToString();

            return dto;
        }

        private static bool IsRuntimeFormat(JsonElement root) =>
            root.TryGetProperty("routingPolicy", out _) || root.TryGetProperty("snapshotId", out _);

        private static ApplicationContextSnapshotDto? MapPublishPayload(PublishedSnapshotPayload? payload)
        {
            if (payload is null) return null;

            var features = payload.Features
                .OrderBy(f => f.FeatureOrder).ThenBy(f => f.Id)
                .ToList();
            var pages = payload.Pages;
            var navigation = payload.Navigation
                .Where(n => n.IsActive)
                .ToList();

            var featureKeys = features.ToDictionary(f => f.Id, FeatureKey);
            var pageKeys = pages.ToDictionary(p => p.Id, PageKey);

            // First navigation route that points at a page, used as that page's route.
            var pageRoutes = navigation
                .Where(n => n.FeaturePageId.HasValue && !string.IsNullOrWhiteSpace(n.Route))
                .GroupBy(n => n.FeaturePageId!.Value)
                .ToDictionary(g => g.Key, g => g.OrderBy(n => n.DisplayOrder).First().Route!);

            return new ApplicationContextSnapshotDto
            {
                OrganizationId = payload.Product?.OrganizationID ?? 0,
                ProductName = payload.Product?.Name,
                ProductCode = payload.Product?.Code,
                ProductShortCode = payload.Product?.ShortCode,
                IsImmutable = true,
                RoutingPolicy = new RoutingPolicyDto(),
                Roles = new List<RoleDto>(),
                LandingRoute = null,

                Features = features.Select(f => new FeatureDto
                {
                    FeatureId = f.Id,
                    Key = featureKeys[f.Id],
                    Name = f.FeatureName ?? featureKeys[f.Id],
                    IsEnabled = f.IsActive,
                    Pages = pages
                        .Where(p => p.ProductFeatureId == f.Id && p.IsActive)
                        .OrderBy(p => p.DisplayOrder).ThenBy(p => p.Id)
                        .Select(p => new PageDto
                        {
                            PageId = p.Id,
                            Key = pageKeys[p.Id],
                            Name = p.PageTitle ?? pageKeys[p.Id],
                            Route = pageRoutes.GetValueOrDefault(p.Id)
                                    ?? (f.DefaultPageId == p.Id ? f.DefaultRoute : null)
                                    ?? string.Empty
                        })
                        .ToList()
                }).ToList(),

                Navigation = new NavigationModelDto
                {
                    Items = navigation
                        .OrderBy(n => n.DisplayOrder).ThenBy(n => n.Id)
                        .Select(n => new NavigationItemDto
                        {
                            Id = n.Id,
                            ParentId = n.ParentId,
                            Type = n.NavigationType.ToString(),
                            Name = n.Name,
                            Icon = n.Icon,
                            Route = n.Route,
                            FeatureKey = n.ProductFeatureId.HasValue ? featureKeys.GetValueOrDefault(n.ProductFeatureId.Value) : null,
                            PageKey = n.FeaturePageId.HasValue ? pageKeys.GetValueOrDefault(n.FeaturePageId.Value) : null,
                            DisplayOrder = n.DisplayOrder,
                            IsVisible = n.IsVisible
                        })
                        .ToList()
                }
            };
        }

        private static string FeatureKey(ProductFeature f) =>
            string.IsNullOrWhiteSpace(f.FeatureCode) ? $"feature-{f.Id}" : f.FeatureCode!;

        private static string PageKey(FeaturePage p) =>
            string.IsNullOrWhiteSpace(p.Slug) ? $"page-{p.Id}" : p.Slug!;

        #endregion

        #region Read model

        /// <summary>The parts of the Studio publish payload the runtime context needs.</summary>
        private sealed class PublishedSnapshotPayload
        {
            public global::DoWhatta.Platform.Entities.Product? Product { get; set; }
            public List<ProductFeature> Features { get; set; } = new();
            public List<FeaturePage> Pages { get; set; } = new();
            public List<ProductNavigation> Navigation { get; set; } = new();
        }

        #endregion
    }
}
