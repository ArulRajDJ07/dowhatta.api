using System.Text.Json;
using System.Text.Json.Serialization;
using DoWhatta.Platform.DTO.Runtime.Metadata;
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
    /// Roles come from the payload's roles and role access (see <see cref="MapRoles"/>); payloads published before
    /// roles existed have none, so <see cref="ApplicationContextSnapshotDto.Roles"/> stays empty and nothing is
    /// filtered by role. The routing policy keeps its runtime defaults.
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

            // Role keys attached to each feature (whole feature) and each page (directly or through its feature).
            var roleKeyById = payload.Roles.ToDictionary(r => r.Id, r => r.RoleKey);
            var access = payload.RoleAccess.Where(a => roleKeyById.ContainsKey(a.ProductRoleId)).ToList();
            var featureRoles = access.Where(a => a.FeaturePageId is null)
                .ToLookup(a => a.ProductFeatureId, a => roleKeyById[a.ProductRoleId]);
            var pageOnlyRoles = access.Where(a => a.FeaturePageId.HasValue)
                .ToLookup(a => a.FeaturePageId!.Value, a => roleKeyById[a.ProductRoleId]);
            List<string> PageRoles(FeaturePage p) => featureRoles[p.ProductFeatureId].Concat(pageOnlyRoles[p.Id])
                .Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(k => k, StringComparer.OrdinalIgnoreCase).ToList();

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
                Roles = MapRoles(payload, featureKeys, pageKeys),
                LandingRoute = string.IsNullOrWhiteSpace(payload.Product?.LandingRoute) ? null : payload.Product!.LandingRoute,
                AppSettings = ProductRuntimeConfig.AppSettings(payload.Product?.WorkflowJson),

                Features = features.Select(f => new FeatureDto
                {
                    FeatureId = f.Id,
                    Key = featureKeys[f.Id],
                    Name = f.FeatureName ?? featureKeys[f.Id],
                    IsEnabled = f.IsActive,
                    AllowedRoles = featureRoles[f.Id].Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(k => k, StringComparer.OrdinalIgnoreCase).ToList(),
                    Pages = pages
                        .Where(p => p.ProductFeatureId == f.Id && p.IsActive)
                        .OrderBy(p => p.DisplayOrder).ThenBy(p => p.Id)
                        .Select(p => new PageDto
                        {
                            PageId = p.Id,
                            Key = pageKeys[p.Id],
                            Name = p.PageTitle ?? pageKeys[p.Id],
                            // Linked menu route, then the feature's default route, then the page slug.
                            Route = pageRoutes.GetValueOrDefault(p.Id)
                                    ?? (f.DefaultPageId == p.Id && !string.IsNullOrWhiteSpace(f.DefaultRoute) ? f.DefaultRoute : null)
                                    ?? p.Slug
                                    ?? string.Empty,
                            AllowedRoles = PageRoles(p),
                            RouteParams = RouteParamsOf(pageRoutes.GetValueOrDefault(p.Id)
                                    ?? (f.DefaultPageId == p.Id && !string.IsNullOrWhiteSpace(f.DefaultRoute) ? f.DefaultRoute : null)
                                    ?? p.Slug),
                            SaveConfigJson = string.IsNullOrWhiteSpace(p.SaveConfigJson) ? null : p.SaveConfigJson,
                            WorkflowJson = string.IsNullOrWhiteSpace(p.WorkflowJson) ? null : p.WorkflowJson,
                            Sections = MapSections(payload, p.Id)
                        })
                        .ToList()
                }).ToList(),

                Entities = payload.Entities
                    .OrderBy(e => e.Id)
                    .Select(e => new EntityDto
                    {
                        EntityId = e.Id,
                        Name = e.EntityName,
                        TableName = e.TableName,
                        DatabaseMarker = e.DatabaseMarker,
                        PrimaryKey = e.PrimaryKey,
                        FeatureKey = featureKeys.GetValueOrDefault(e.FeatureId),
                        PageKey = pageKeys.GetValueOrDefault(e.PageID),
                        SectionId = e.SectionId > 0 ? e.SectionId : null,
                        Properties = payload.EntityProperties
                            .Where(p => p.EntityMetaModelId == e.Id)
                            .OrderBy(p => p.Id)
                            .Select(p => new EntityPropertyDto
                            {
                                PropertyId = p.Id,
                                Name = p.PropertyName,
                                Type = p.PropertyType,
                                IsRequired = p.IsRequired,
                                MaxLength = p.MaxLength,
                                ForeignKeyEntity = p.ForeignKeyEntity,
                                NavigationProperty = p.NavigationProperty
                            })
                            .ToList()
                    })
                    .ToList(),

                Navigation = new NavigationModelDto
                {
                    Items = navigation
                        .OrderBy(n => n.DisplayOrder).ThenBy(n => n.Id)
                        .Select(n => new NavigationItemDto
                        {
                            Id = n.Id,
                            ParentId = n.ParentId,
                            Type = n.NavigationType.ToString(),
                            Platform = n.Platform.ToString(),
                            Name = n.Name,
                            Icon = n.Icon,
                            Route = n.Route,
                            FeatureKey = n.ProductFeatureId.HasValue ? featureKeys.GetValueOrDefault(n.ProductFeatureId.Value) : null,
                            PageKey = MenuPageKey(n, pages, pageKeys),
                            DisplayOrder = n.DisplayOrder,
                            IsVisible = n.IsVisible
                        })
                        .ToList()
                }
            };
        }

        private static List<string>? RouteParamsOf(string? route) =>
            route is not null && route.Contains('{') && RouteTemplate.TryParse(route, out _) is { HasParameters: true } t
                ? t.Parameters.ToList()
                : null;

        // The page a menu item opens: its FeaturePageId when set; otherwise the active page of the same feature whose
        // slug equals the menu route (menus created before FeaturePageId existed carry only feature and route).
        private static string? MenuPageKey(ProductNavigation n, List<FeaturePage> pages, Dictionary<int, string> pageKeys)
        {
            if (n.FeaturePageId.HasValue) return pageKeys.GetValueOrDefault(n.FeaturePageId.Value);
            if (!n.ProductFeatureId.HasValue || string.IsNullOrWhiteSpace(n.Route)) return null;

            var route = n.Route.Trim('/');
            var match = pages.FirstOrDefault(p => p.ProductFeatureId == n.ProductFeatureId.Value && p.IsActive
                && !string.IsNullOrWhiteSpace(p.Slug)
                && string.Equals(p.Slug.Trim('/'), route, StringComparison.OrdinalIgnoreCase));
            return match is null ? null : pageKeys[match.Id];
        }

        // Sections of a page in display order, each with its fields. Inactive sections are left out, as inactive pages are.
        // Fields are not filtered on IsActive: it defaults to false on fields created through the API, so it is
        // passed through as isActive instead. Deleted sections and fields never reach the payload.
        private static List<SectionDto> MapSections(PublishedSnapshotPayload payload, int pageId) =>
            payload.Sections
                .Where(s => s.FeaturePageId == pageId && s.IsActive)
                .OrderBy(s => s.DisplayOrder).ThenBy(s => s.Id)
                .Select(s => new SectionDto
                {
                    SectionId = s.Id,
                    Name = s.PageTitle,
                    EntityName = s.EntityName,
                    Description = s.Description,
                    DisplayOrder = s.DisplayOrder,
                    IsVisible = s.IsVisible,
                    LayoutTemplate = s.LayoutTemplate,
                    SaveConfigJson = s.SaveConfigJson,
                    WorkflowJson = s.WorkflowJson,
                    Fields = payload.Fields
                        .Where(f => f.PageSectionId == s.Id)
                        .OrderBy(f => f.DisplayOrder ?? 0).ThenBy(f => f.Id)
                        .Select(f => ToField(f))
                        .ToList()
                })
                .ToList();

        // A field as the runtime shows it. OptionsJson stays as stored; options / optionsSource are read from it too.
        private static FieldDto ToField(PageField f)
        {
            var read = FieldOptionsReader.Read(f.OptionsJson);
            return new FieldDto
            {
                FieldId = f.Id,
                Name = f.FieldName,
                EntityFieldName = f.EntityFieldName,
                FieldType = f.FieldType.ToString(),
                Placeholder = f.Placeholder,
                Tooltip = f.Tooltip,
                Value = f.Value,
                DisplayOrder = f.DisplayOrder ?? 0,
                Row = f.Row,
                Width = f.Width,
                IsRequired = f.IsRequired,
                IsVisible = f.IsVisible,
                IsReadOnly = f.IsReadOnly,
                IsActive = f.IsActive,
                CssClass = f.CssClass,
                Style = f.Style,
                OptionsJson = f.OptionsJson,
                ValidationRulesJson = f.ValidationRulesJson,
                RenderConditionExpression = f.RenderConditionExpression,
                Options = read.Options,
                OptionsSource = read.Source
            };
        }

        /// <summary>
        /// One <see cref="RoleDto"/> per role, with permission codes the runtime and the shells can check:
        /// <c>runtime.access</c>; <c>feature.{featureKey}.view</c> for a whole feature; <c>page.{pageKey}.view</c> for
        /// each page it may open, and <c>page.{pageKey}.edit</c> where access has CanEdit. The role's landing route
        /// comes from the product's WorkflowJson "roleLandingRoutes" (see <see cref="ProductRuntimeConfig"/>).
        /// </summary>
        private static List<RoleDto> MapRoles(PublishedSnapshotPayload payload, Dictionary<int, string> featureKeys, Dictionary<int, string> pageKeys)
        {
            var activePagesByFeature = payload.Pages.Where(p => p.IsActive).ToLookup(p => p.ProductFeatureId);
            var landingByRole = ProductRuntimeConfig.RoleLandingRoutes(payload.Product?.WorkflowJson);
            var accessByRole = payload.RoleAccess.ToLookup(a => a.ProductRoleId);

            return payload.Roles
                .OrderBy(r => r.DisplayOrder).ThenBy(r => r.Id)
                .Select(r =>
                {
                    var perms = new List<string> { "runtime.access" };
                    void Page(int pageId, bool edit)
                    {
                        if (!pageKeys.TryGetValue(pageId, out var pk)) return;
                        perms.Add($"page.{pk}.view");
                        if (edit) perms.Add($"page.{pk}.edit");
                    }
                    foreach (var a in accessByRole[r.Id])
                    {
                        if (!featureKeys.TryGetValue(a.ProductFeatureId, out var fk)) continue;
                        if (a.FeaturePageId is null)
                        {
                            perms.Add($"feature.{fk}.view");
                            foreach (var p in activePagesByFeature[a.ProductFeatureId]) Page(p.Id, a.CanEdit);
                        }
                        else Page(a.FeaturePageId.Value, a.CanEdit);
                    }
                    return new RoleDto
                    {
                        RoleKey = r.RoleKey,
                        Name = r.Name,
                        Permissions = perms.Distinct(StringComparer.OrdinalIgnoreCase).ToList(),
                        LandingRoute = landingByRole.GetValueOrDefault(r.RoleKey)
                    };
                })
                .ToList();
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
            public List<PageSection> Sections { get; set; } = new();
            public List<PageField> Fields { get; set; } = new();
            public List<ProductNavigation> Navigation { get; set; } = new();
            public List<EntityMetaModel> Entities { get; set; } = new();
            public List<EntityPropertyMetaModel> EntityProperties { get; set; } = new();
            public List<ProductRole> Roles { get; set; } = new();
            public List<ProductRoleAccess> RoleAccess { get; set; } = new();
        }

        #endregion
    }
}
