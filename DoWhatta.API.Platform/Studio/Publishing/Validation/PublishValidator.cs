using System.Text.Json;
using DoWhatta.API.Studio.Publishing.Models;
using DoWhatta.Platform.Core.DependencyInjection;
using DoWhatta.Platform.DTO.Runtime.Metadata;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Studio.Publishing.Validation
{
    public interface IPublishValidator
    {
        PublishValidationResult Validate(int productId, ApplicationContextSnapshotPayload payload);
    }

    /// <summary>
    /// Checks a built publish payload before it is stored. Only rows the runtime uses are checked:
    /// active features, active pages of those features, active sections, and active menus. Page routes are
    /// resolved the way the runtime resolves them (linked menu route, then the feature's default route, then the slug).
    /// </summary>
    public sealed class PublishValidator : IPublishValidator, IscopedService
    {
        public PublishValidationResult Validate(int productId, ApplicationContextSnapshotPayload payload)
        {
            var result = new PublishValidationResult { ProductId = productId };
            void Error(string code, string path, string message) => result.Errors.Add(new(code, path, message));
            void Warn(string code, string path, string message) => result.Warnings.Add(new(code, path, message));

            var product = payload.Product;
            if (product is null)
            {
                Error("PRODUCT_NOT_FOUND", $"product:{productId}", "The product does not exist or was deleted.");
                return result;
            }

            var features = payload.Features.Where(f => f.IsActive).ToList();
            var featureIds = features.Select(f => f.Id).ToHashSet();
            var pages = payload.Pages.Where(p => p.IsActive && featureIds.Contains(p.ProductFeatureId)).ToList();
            var pageById = pages.ToDictionary(p => p.Id);
            var allPageIds = payload.Pages.Select(p => p.Id).ToHashSet();
            var sections = payload.Sections.Where(s => s.IsActive && pageById.ContainsKey(s.FeaturePageId)).ToList();
            var sectionIds = sections.Select(s => s.Id).ToHashSet();
            var fields = payload.Fields.Where(f => sectionIds.Contains(f.PageSectionId)).ToList();
            var menus = payload.Navigation.Where(n => n.IsActive).ToList();
            var menuIds = payload.Navigation.Select(n => n.Id).ToHashSet();

            // Product
            if (features.Count == 0)
                Error("NO_FEATURES", $"product:{product.Id}", "The product has no active features.");
            CheckJson(product.WorkflowJson, "WorkflowJson", $"product:{product.Id}", Error);

            // Features
            foreach (var f in features)
            {
                var path = $"feature:{f.Id}";
                if (string.IsNullOrWhiteSpace(f.FeatureCode))
                    Warn("FEATURE_CODE_MISSING", path, $"Feature '{f.FeatureName}' has no code; the runtime uses 'feature-{f.Id}' as its key.");
                if (f.DefaultPageId > 0 && !pageById.ContainsKey(f.DefaultPageId))
                    Error("DEFAULT_PAGE_INVALID", path, $"Feature '{f.FeatureName}' has default page {f.DefaultPageId}, which is not an active page of this feature's product.");
                else if (f.DefaultPageId > 0 && pageById[f.DefaultPageId].ProductFeatureId != f.Id)
                    Error("DEFAULT_PAGE_INVALID", path, $"Feature '{f.FeatureName}' has default page {f.DefaultPageId}, which belongs to another feature.");
                CheckJson(f.WorkflowJson, "WorkflowJson", path, Error);
            }
            foreach (var dup in features.Where(f => !string.IsNullOrWhiteSpace(f.FeatureCode))
                         .GroupBy(f => f.FeatureCode!.Trim(), StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1))
                Error("FEATURE_CODE_DUPLICATE", string.Join(",", dup.Select(f => $"feature:{f.Id}")), $"Feature code '{dup.Key}' is used by {dup.Count()} features.");

            // Pages and their resolved routes
            var menuRouteByPage = menus
                .Where(n => n.FeaturePageId.HasValue && !string.IsNullOrWhiteSpace(n.Route))
                .GroupBy(n => n.FeaturePageId!.Value)
                .ToDictionary(g => g.Key, g => g.OrderBy(n => n.DisplayOrder).First().Route!);
            var featureById = features.ToDictionary(f => f.Id);
            var routeByPage = new Dictionary<int, string>();
            foreach (var p in pages)
            {
                var f = featureById[p.ProductFeatureId];
                var route = menuRouteByPage.GetValueOrDefault(p.Id)
                            ?? (f.DefaultPageId == p.Id && !string.IsNullOrWhiteSpace(f.DefaultRoute) ? f.DefaultRoute : null)
                            ?? p.Slug;
                var path = $"page:{p.Id}";
                if (string.IsNullOrWhiteSpace(route))
                    Warn("PAGE_ROUTE_MISSING", path, $"Page '{p.PageTitle}' has no route: no menu links to it, it is not its feature's default page with a route, and it has no slug.");
                else
                {
                    routeByPage[p.Id] = Normalize(route);
                    if (route.Contains('{') || route.Contains('}'))
                    {
                        if (RouteTemplate.TryParse(route, out var routeError) is null)
                            Error("PAGE_ROUTE_PARAM_INVALID", path, $"Route '{route}' of page '{p.PageTitle}': {routeError}");
                    }
                }
                CheckJson(p.SaveConfigJson, "SaveConfigJson", path, Error);
                CheckJson(p.WorkflowJson, "WorkflowJson", path, Error);
            }
            // Parameter names do not count: "tasks/{id}" and "tasks/{taskId}" are the same route.
            foreach (var dup in routeByPage.GroupBy(kv => RouteTemplate.TryParse(kv.Value, out _)?.Shape ?? kv.Value, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1))
                Error("PAGE_ROUTE_DUPLICATE", string.Join(",", dup.Select(kv => $"page:{kv.Key}")), $"Route '{dup.Key}' resolves to {dup.Count()} pages.");

            // Sections and fields
            foreach (var s in sections)
            {
                CheckJson(s.SaveConfigJson, "SaveConfigJson", $"section:{s.Id}", Error);
                CheckJson(s.WorkflowJson, "WorkflowJson", $"section:{s.Id}", Error);
            }
            foreach (var fd in fields)
            {
                var path = $"field:{fd.Id}";
                if (string.IsNullOrWhiteSpace(fd.EntityFieldName))
                    Warn("FIELD_BINDING_MISSING", path, $"Field '{fd.FieldName}' has no EntityFieldName, so its value is not saved.");
                CheckJson(fd.OptionsJson, "OptionsJson", path, Error);
                var options = FieldOptionsReader.Read(fd.OptionsJson);
                // A button, link or map keeps other settings in OptionsJson (a tile's trend keys), not a list of choices.
                if (options.Problem is not null && !NotChoiceTypes.Contains(fd.FieldType) && !string.IsNullOrWhiteSpace(fd.OptionsJson) && IsJson(fd.OptionsJson))
                    Warn("FIELD_OPTIONS_INVALID", path, $"Field '{fd.FieldName}': {options.Problem}");
                else if (ChoiceTypes.Contains(fd.FieldType) && string.IsNullOrWhiteSpace(fd.OptionsJson))
                    Warn("FIELD_OPTIONS_MISSING", path, $"Field '{fd.FieldName}' is a {fd.FieldType} with no OptionsJson, so it has nothing to choose from. Give it a list, or a source such as {{\"lookup\":\"apartments\"}}.");
                CheckJson(fd.ValidationRulesJson, "ValidationRulesJson", path, Error);
            }

            // Menus
            foreach (var n in menus)
            {
                var path = $"menu:{n.Id}";
                if (n.ParentId.HasValue && n.ParentId.Value != 0 && !menuIds.Contains(n.ParentId.Value))
                    Error("MENU_PARENT_INVALID", path, $"Menu '{n.Name}' has parent {n.ParentId}, which does not exist in this product.");
                if (n.FeaturePageId.HasValue && n.FeaturePageId.Value != 0 && !pageById.ContainsKey(n.FeaturePageId.Value))
                    Error("MENU_PAGE_INVALID", path, allPageIds.Contains(n.FeaturePageId.Value)
                        ? $"Menu '{n.Name}' links to page {n.FeaturePageId}, which is inactive or under an inactive feature."
                        : $"Menu '{n.Name}' links to page {n.FeaturePageId}, which does not exist in this product.");
                if (n.ProductFeatureId.HasValue && n.ProductFeatureId.Value != 0 && !featureIds.Contains(n.ProductFeatureId.Value))
                    Error("MENU_FEATURE_INVALID", path, $"Menu '{n.Name}' links to feature {n.ProductFeatureId}, which is not an active feature of this product.");
                if (n.NavigationType == NavigationType.Menu)
                {
                    if (string.IsNullOrWhiteSpace(n.Route) && !(n.FeaturePageId > 0))
                        Error("MENU_ROUTE_MISSING", path, $"Menu '{n.Name}' has no route and no page, so it leads nowhere.");
                    else if (!(n.FeaturePageId > 0))
                        Warn("MENU_PAGE_MISSING", path, $"Menu '{n.Name}' is not linked to a page.");
                }
            }

            // Roles
            var roleIds = payload.Roles.Select(r => r.Id).ToHashSet();
            foreach (var dup in payload.Roles.GroupBy(r => r.RoleKey.Trim(), StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1))
                Error("ROLE_KEY_DUPLICATE", string.Join(",", dup.Select(r => $"role:{r.Id}")), $"Role key '{dup.Key}' is used by {dup.Count()} roles.");
            var allFeatureIds = payload.Features.Select(f => f.Id).ToHashSet();
            foreach (var a in payload.RoleAccess.Where(a => roleIds.Contains(a.ProductRoleId)))
            {
                var path = $"role:{a.ProductRoleId}";
                if (!allFeatureIds.Contains(a.ProductFeatureId))
                    Error("ROLE_FEATURE_INVALID", path, $"Role access links to feature {a.ProductFeatureId}, which is not a feature of this product.");
                else if (a.FeaturePageId.HasValue && payload.Pages.FirstOrDefault(p => p.Id == a.FeaturePageId.Value)?.ProductFeatureId != a.ProductFeatureId)
                    Error("ROLE_PAGE_INVALID", path, $"Role access links to page {a.FeaturePageId}, which is not a page of feature {a.ProductFeatureId}.");
            }
            if (payload.Roles.Count > 0)
            {
                var accessFeatures = payload.RoleAccess.Where(a => a.FeaturePageId is null).Select(a => a.ProductFeatureId).ToHashSet();
                var accessPages = payload.RoleAccess.Where(a => a.FeaturePageId.HasValue).Select(a => a.FeaturePageId!.Value).ToHashSet();
                var open = pages.Where(p => !accessFeatures.Contains(p.ProductFeatureId) && !accessPages.Contains(p.Id)).ToList();
                if (open.Count > 0)
                    Warn("PAGES_OPEN_TO_ALL", string.Join(",", open.Select(p => $"page:{p.Id}")),
                        $"{open.Count} page(s) have no role attached, so every signed-in user can open them: {string.Join(", ", open.Select(p => p.Slug ?? p.PageTitle))}.");
                foreach (var r in payload.Roles.Where(r => !payload.RoleAccess.Any(a => a.ProductRoleId == r.Id)))
                    Warn("ROLE_WITHOUT_ACCESS", $"role:{r.Id}", $"Role '{r.RoleKey}' is not attached to any feature or page.");
            }

            // Landing route
            var knownRoutes = routeByPage.Values
                .Concat(menus.Where(n => !string.IsNullOrWhiteSpace(n.Route)).Select(n => Normalize(n.Route!)))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrWhiteSpace(product.LandingRoute))
                Warn("LANDING_ROUTE_MISSING", $"product:{product.Id}", "The product has no landing route; the runtime opens the first menu.");
            else if (product.LandingRoute.Contains('{'))
                Error("LANDING_ROUTE_INVALID", $"product:{product.Id}", $"Landing route '{product.LandingRoute}' has parameters; a landing route must be a plain route.");
            else if (!knownRoutes.Contains(Normalize(product.LandingRoute)))
                Error("LANDING_ROUTE_INVALID", $"product:{product.Id}", $"Landing route '{product.LandingRoute}' does not match any page or menu route.");

            // Role landing routes (Product.WorkflowJson "roleLandingRoutes")
            var roleLanding = ProductRuntimeConfig.RoleLandingRoutes(product.WorkflowJson);
            foreach (var (roleKey, route) in roleLanding)
            {
                var path = $"product:{product.Id}";
                var role = payload.Roles.FirstOrDefault(r => string.Equals(r.RoleKey.Trim(), roleKey, StringComparison.OrdinalIgnoreCase));
                if (role is null)
                {
                    Warn("ROLE_LANDING_UNKNOWN_ROLE", path, $"roleLandingRoutes names role '{roleKey}', which this product does not have.");
                    continue;
                }
                var pageIds = routeByPage.Where(kv => string.Equals(kv.Value, Normalize(route), StringComparison.OrdinalIgnoreCase)).Select(kv => kv.Key).ToList();
                if (pageIds.Count == 0)
                {
                    Error("ROLE_LANDING_INVALID", $"role:{role.Id}", $"Landing route '{route}' of role '{roleKey}' does not match any page route.");
                    continue;
                }
                var page = pageById[pageIds[0]];
                var roleAccess = payload.RoleAccess.Where(a => a.ProductRoleId == role.Id).ToList();
                var pageHasRoles = payload.RoleAccess.Any(a => (a.FeaturePageId is null && a.ProductFeatureId == page.ProductFeatureId) || a.FeaturePageId == page.Id);
                var roleMayOpen = !pageHasRoles || roleAccess.Any(a => (a.FeaturePageId is null && a.ProductFeatureId == page.ProductFeatureId) || a.FeaturePageId == page.Id);
                if (!roleMayOpen)
                    Error("ROLE_LANDING_NOT_ALLOWED", $"role:{role.Id}", $"Role '{roleKey}' lands on '{route}' but may not open that page.");
            }

            return result;
        }

        // Field types whose OptionsJson holds other settings, not choices.
        private static readonly HashSet<PageFieldType> NotChoiceTypes = new() { PageFieldType.Button, PageFieldType.IconButton, PageFieldType.Link, PageFieldType.Map };

        // Field types that need choices: DropDown, MultiSelect, RadioButton, the checkbox lists and AutoComplete.
        private static readonly HashSet<PageFieldType> ChoiceTypes = new()
        {
            PageFieldType.DropDown, PageFieldType.MultiSelect, PageFieldType.RadioButton, PageFieldType.CheckBoxSingleSelect,
            PageFieldType.CheckBoxMultiSelect, PageFieldType.AutoComplete
        };

        private static bool IsJson(string json)
        {
            try { using var _ = JsonDocument.Parse(json); return true; }
            catch (JsonException) { return false; }
        }

        private static string Normalize(string route) => route.Trim().Trim('/');

        private static void CheckJson(string? json, string column, string path, Action<string, string, string> error)
        {
            if (string.IsNullOrWhiteSpace(json)) return;
            try { using var _ = JsonDocument.Parse(json); }
            catch (JsonException ex) { error("INVALID_JSON", path, $"{column} is not valid JSON: {ex.Message}"); }
        }
    }
}
