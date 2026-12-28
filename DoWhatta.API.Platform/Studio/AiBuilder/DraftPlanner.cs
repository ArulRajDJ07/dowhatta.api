using System.Text.Json;
using DoWhatta.API.Studio.Publishing.Models;
using DoWhatta.API.Studio.Publishing.Services;
using DoWhatta.API.Studio.Publishing.Validation;
using DoWhatta.Platform.Core.DependencyInjection;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Studio.AiBuilder
{
    /// <summary>
    /// What a draft would do to the product: its new errors and warnings, and the rows it would write.
    /// Issue paths for rows the draft adds read "item:{sequence}".
    /// </summary>
    public sealed class DraftPlan
    {
        public List<PublishIssue> Errors { get; } = new();
        public List<PublishIssue> Warnings { get; } = new();
        public bool IsValid => Errors.Count == 0;

        /// <summary>Changes in apply order. Not serialized.</summary>
        internal List<PlannedChange> Changes { get; } = new();

        /// <summary>Temporary ids handed to rows the draft adds; above every id in the product.</summary>
        internal HashSet<int> TempIds { get; } = new();
    }

    /// <summary>
    /// One change ready to write. New rows carry temporary ids (<see cref="DraftPlan.TempIds"/>), and so do references to rows
    /// added earlier in the same draft; the applier swaps them for real ids as it inserts.
    /// </summary>
    internal sealed record PlannedChange(AiDraftItem Item, object? NewRow, string? SetTarget, int SetTargetId, string? SetJson);

    public interface IDraftPlanner
    {
        /// <summary>Applies the draft's items to a copy of <paramref name="current"/> and runs publish validation on it.</summary>
        DraftPlan Plan(int productId, ApplicationContextSnapshotPayload current, IEnumerable<AiDraftItem> items);
    }

    /// <summary>
    /// Checks a draft without writing anything. Problems the draft adds are reported; problems the product already
    /// had are not. Items marked Removed are skipped.
    /// </summary>
    public sealed class DraftPlanner(IPublishValidator validator) : IDraftPlanner, IscopedService
    {
        private static readonly HashSet<string> PropertyTypes = new(StringComparer.OrdinalIgnoreCase)
        {
            "string", "int", "long", "decimal", "double", "bool", "DateTime", "DateTimeOffset", "DateOnly", "TimeOnly", "Guid"
        };

        public DraftPlan Plan(int productId, ApplicationContextSnapshotPayload current, IEnumerable<AiDraftItem> items)
        {
            var plan = new DraftPlan();
            var work = Clone(current);
            var active = items.Where(i => i.Status != AiDraftItemStatus.Removed).OrderBy(i => i.Sequence).ToList();

            var refs = new Dictionary<string, (AiDraftItemKind Kind, int TempId)>(StringComparer.OrdinalIgnoreCase);
            var tempPaths = new Dictionary<string, string>(); // "page:1042" -> "item:3"
            // New rows get temporary ids above every id in the product, so the validator treats them like real rows.
            var nextId = new[]
            {
                work.Features.Select(x => x.Id), work.Pages.Select(x => x.Id), work.Sections.Select(x => x.Id),
                work.Fields.Select(x => x.Id), work.Navigation.Select(x => x.Id)
            }.SelectMany(x => x).DefaultIfEmpty(0).Max() + 1;

            // Columns the draft asks for, so fields bound to them are not reported as unbound.
            var pendingColumns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var unknownEntities = new HashSet<string>(StringComparer.OrdinalIgnoreCase); // one DRAFT_ENTITY_UNKNOWN warning per entity
            // A section that lists what an API returns (workflow OnLoad callApi with bindAs "list") shows response properties, not entity
            // columns, so its fields are not checked against the code-builder entity. Existing sections by id, new ones by ref.
            var viewSectionIds = work.Sections.Where(x => IsListView(x.WorkflowJson)).Select(x => x.Id).ToHashSet();
            var viewSectionRefs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var i in active.Where(i => i.Kind == AiDraftItemKind.SetWorkflow))
            {
                if (TryRead<WorkflowProposal>(i, out var w, out _) && w is not null && w.Target?.Trim().ToLowerInvariant() == "section"
                    && !string.IsNullOrWhiteSpace(w.Ref) && IsListView(w.WorkflowJson))
                    viewSectionRefs.Add(w.Ref.Trim());
                else if (w is not null && w.Target?.Trim().ToLowerInvariant() == "section" && w.Id is int wid && IsListView(w.WorkflowJson))
                    viewSectionIds.Add(wid);
            }
            foreach (var i in active.Where(i => i.Kind == AiDraftItemKind.AddEntityProperty))
            {
                if (TryRead<EntityPropertyProposal>(i, out var p, out _) && p is not null)
                    pendingColumns.Add($"{p.EntityName}.{p.PropertyName}");
            }

            foreach (var item in active)
            {
                var path = $"item:{item.Sequence}";
                void Error(string code, string message) => plan.Errors.Add(new(code, path, message));
                void Warn(string code, string message) => plan.Warnings.Add(new(code, path, message));

                int AddRef(string kind, AiDraftItemKind itemKind)
                {
                    var id = nextId++;
                    plan.TempIds.Add(id);
                    tempPaths[$"{kind}:{id}"] = path;
                    if (!string.IsNullOrWhiteSpace(item.Ref))
                    {
                        if (!refs.TryAdd(item.Ref.Trim(), (itemKind, id)))
                            Error("DRAFT_REF_DUPLICATE", $"Ref '{item.Ref}' is used by an earlier item.");
                    }
                    return id;
                }

                int? Resolve(int? id, string? reference, AiDraftItemKind refKind, Func<int, bool> exists, string what)
                {
                    if (!string.IsNullOrWhiteSpace(reference))
                    {
                        if (refs.TryGetValue(reference.Trim(), out var r) && r.Kind == refKind) return r.TempId;
                        Error("DRAFT_REF_UNKNOWN", $"No earlier item adds a {what} with ref '{reference}'.");
                        return null;
                    }
                    if (id is int existing && exists(existing)) return existing;
                    Error("DRAFT_TARGET_UNKNOWN", id is null
                        ? $"Give the {what}'s id or the ref of the item that adds it."
                        : $"The product has no {what} {id}.");
                    return null;
                }

                switch (item.Kind)
                {
                    case AiDraftItemKind.AddFeature:
                    {
                        if (!TryRead<FeatureProposal>(item, out var p, out var err)) { Error("DRAFT_PAYLOAD_INVALID", err!); break; }
                        if (Missing(p!.Name, p.Code)) { Error("DRAFT_PAYLOAD_INVALID", "A feature needs a name and a code."); break; }
                        var row = new ProductFeature
                        {
                            Id = AddRef("feature", item.Kind),
                            ProductId = productId,
                            FeatureName = p.Name.Trim(),
                            FeatureCode = p.Code.Trim(),
                            FeatureMenu = string.IsNullOrWhiteSpace(p.Menu) ? p.Name.Trim() : p.Menu.Trim(),
                            Description = p.Description,
                            FeatureType = p.FeatureType,
                            DefaultRoute = p.DefaultRoute,
                            FeatureOrder = p.DisplayOrder,
                            HasFeatureMenu = p.HasFeatureMenu,
                            IsActive = true
                        };
                        work.Features.Add(row);
                        plan.Changes.Add(new(item, row, null, 0, null));
                        break;
                    }
                    case AiDraftItemKind.AddPage:
                    {
                        if (!TryRead<PageProposal>(item, out var p, out var err)) { Error("DRAFT_PAYLOAD_INVALID", err!); break; }
                        if (Missing(p!.Title, p.EntityName, p.Slug)) { Error("DRAFT_PAYLOAD_INVALID", "A page needs a title, a slug and an entity name."); break; }
                        var featureId = Resolve(p.FeatureId, p.FeatureRef, AiDraftItemKind.AddFeature, id => work.Features.Any(f => f.Id == id), "feature");
                        if (featureId is null) break;
                        var row = new FeaturePage
                        {
                            Id = AddRef("page", item.Kind),
                            ProductFeatureId = featureId.Value,
                            PageTitle = p.Title.Trim(),
                            Slug = p.Slug.Trim(),
                            EntityName = p.EntityName.Trim(),
                            Description = p.Description,
                            ShowInMenu = p.ShowInMenu,
                            DisplayOrder = p.DisplayOrder,
                            IsActive = true,
                            IsVisible = true
                        };
                        work.Pages.Add(row);
                        plan.Changes.Add(new(item, row, null, 0, null));
                        break;
                    }
                    case AiDraftItemKind.AddSection:
                    {
                        if (!TryRead<SectionProposal>(item, out var p, out var err)) { Error("DRAFT_PAYLOAD_INVALID", err!); break; }
                        if (Missing(p!.Title, p.EntityName)) { Error("DRAFT_PAYLOAD_INVALID", "A section needs a title and an entity name."); break; }
                        var pageId = Resolve(p.PageId, p.PageRef, AiDraftItemKind.AddPage, id => work.Pages.Any(x => x.Id == id), "page");
                        if (pageId is null) break;
                        var row = new PageSection
                        {
                            Id = AddRef("section", item.Kind),
                            FeaturePageId = pageId.Value,
                            PageTitle = p.Title.Trim(),
                            EntityName = p.EntityName.Trim(),
                            Description = p.Description,
                            DisplayOrder = p.DisplayOrder,
                            LayoutTemplate = p.LayoutTemplate,
                            IsActive = true,
                            IsVisible = true
                        };
                        work.Sections.Add(row);
                        plan.Changes.Add(new(item, row, null, 0, null));
                        break;
                    }
                    case AiDraftItemKind.AddField:
                    {
                        if (!TryRead<FieldProposal>(item, out var p, out var err)) { Error("DRAFT_PAYLOAD_INVALID", err!); break; }
                        if (Missing(p!.Label, p.EntityFieldName)) { Error("DRAFT_PAYLOAD_INVALID", "A field needs a label and an entity field name."); break; }
                        if (!Enum.TryParse<PageFieldType>(p.FieldType, true, out var type) || !Enum.IsDefined(type))
                        {
                            Error("DRAFT_FIELD_TYPE_UNKNOWN", $"'{p.FieldType}' is not a field type.");
                            break;
                        }
                        var sectionId = Resolve(p.SectionId, p.SectionRef, AiDraftItemKind.AddSection, id => work.Sections.Any(x => x.Id == id), "section");
                        if (sectionId is null) break;
                        if (!IsJson(p.OptionsJson, out var bad) ) Error("DRAFT_JSON_INVALID", $"OptionsJson is not valid JSON: {bad}");
                        if (!IsJson(p.ValidationRulesJson, out bad)) Error("DRAFT_JSON_INVALID", $"ValidationRulesJson is not valid JSON: {bad}");

                        var section = work.Sections.First(s => s.Id == sectionId);
                        var isView = !string.IsNullOrWhiteSpace(p.SectionRef) ? viewSectionRefs.Contains(p.SectionRef.Trim()) : viewSectionIds.Contains(sectionId.Value);
                        var entity = work.Entities.FirstOrDefault(e => string.Equals(e.EntityName, section.EntityName, StringComparison.OrdinalIgnoreCase));
                        if (isView) { }
                        else if (entity is null)
                        {
                            if (unknownEntities.Add(section.EntityName ?? string.Empty))
                                Warn("DRAFT_ENTITY_UNKNOWN", $"Section entity '{section.EntityName}' is not in the code builder, so its fields cannot be checked.");
                        }
                        else if (!work.EntityProperties.Any(x => x.EntityMetaModelId == entity.Id && string.Equals(x.PropertyName, p.EntityFieldName, StringComparison.OrdinalIgnoreCase))
                                 && !pendingColumns.Contains($"{entity.EntityName}.{p.EntityFieldName}"))
                            Warn("DRAFT_FIELD_UNBOUND", $"'{entity.EntityName}' has no property '{p.EntityFieldName}', and the draft does not add one; the field will not save.");

                        var row = new PageField
                        {
                            Id = AddRef("field", item.Kind),
                            PageSectionId = sectionId.Value,
                            FieldName = p.Label.Trim(),
                            EntityFieldName = p.EntityFieldName.Trim(),
                            FieldType = type,
                            IsRequired = p.IsRequired,
                            Placeholder = p.Placeholder,
                            Tooltip = p.Tooltip,
                            OptionsJson = p.OptionsJson,
                            ValidationRulesJson = p.ValidationRulesJson,
                            DisplayOrder = p.DisplayOrder,
                            Width = p.Width,
                            IsActive = true,
                            IsVisible = true
                        };
                        work.Fields.Add(row);
                        plan.Changes.Add(new(item, row, null, 0, null));
                        break;
                    }
                    case AiDraftItemKind.AddMenuItem:
                    {
                        if (!TryRead<MenuItemProposal>(item, out var p, out var err)) { Error("DRAFT_PAYLOAD_INVALID", err!); break; }
                        if (Missing(p!.Name)) { Error("DRAFT_PAYLOAD_INVALID", "A menu item needs a name."); break; }
                        if (!Enum.TryParse<NavigationPlatform>(p.Platform, true, out var platform) || !Enum.IsDefined(platform))
                        {
                            Error("DRAFT_PAYLOAD_INVALID", $"'{p.Platform}' is not a platform; use Portal or Mobile.");
                            break;
                        }
                        var isCategory = string.Equals(p.Type, "Category", StringComparison.OrdinalIgnoreCase);
                        if (!isCategory && !string.IsNullOrWhiteSpace(p.Type) && !string.Equals(p.Type, "Menu", StringComparison.OrdinalIgnoreCase))
                        {
                            Error("DRAFT_PAYLOAD_INVALID", $"Menu type '{p.Type}' must be Menu or Category.");
                            break;
                        }
                        int? parentId = p.ParentId;
                        if (!string.IsNullOrWhiteSpace(p.ParentRef) || p.ParentId is not null)
                        {
                            parentId = Resolve(p.ParentId, p.ParentRef, AiDraftItemKind.AddMenuItem, id => work.Navigation.Any(n => n.Id == id), "menu");
                            if (parentId is null) break;
                        }
                        int? featureId = p.FeatureId;
                        if (!string.IsNullOrWhiteSpace(p.FeatureRef) || p.FeatureId is not null)
                        {
                            featureId = Resolve(p.FeatureId, p.FeatureRef, AiDraftItemKind.AddFeature, id => work.Features.Any(f => f.Id == id), "feature");
                            if (featureId is null) break;
                        }
                        int? pageId = null;
                        if (p.PageId is not null || !string.IsNullOrWhiteSpace(p.PageRef))
                        {
                            pageId = Resolve(p.PageId, p.PageRef, AiDraftItemKind.AddPage, id => work.Pages.Any(x => x.Id == id), "page");
                            if (pageId is null) break;
                        }
                        var row = new ProductNavigation
                        {
                            Id = AddRef("menu", item.Kind),
                            ProductId = productId,
                            Platform = platform,
                            ParentId = parentId,
                            NavigationType = isCategory ? NavigationType.Category : NavigationType.Menu,
                            NavigationGroup = NavigationGroup.Application,
                            Name = p.Name.Trim(),
                            Icon = p.Icon,
                            Route = p.Route,
                            DisplayOrder = p.DisplayOrder,
                            IsVisible = true,
                            IsActive = true,
                            ProductFeatureId = featureId,
                            FeaturePageId = pageId
                        };
                        work.Navigation.Add(row);
                        plan.Changes.Add(new(item, row, null, 0, null));
                        break;
                    }
                    case AiDraftItemKind.GrantRoleAccess:
                    {
                        if (!TryRead<RoleAccessProposal>(item, out var p, out var err)) { Error("DRAFT_PAYLOAD_INVALID", err!); break; }
                        var role = work.Roles.FirstOrDefault(r => !r.IsDeleted && string.Equals(r.RoleKey.Trim(), p!.RoleKey?.Trim(), StringComparison.OrdinalIgnoreCase));
                        if (role is null) { Error("DRAFT_ROLE_UNKNOWN", $"The product has no role '{p!.RoleKey}'. Roles are made in Studio's roles screen."); break; }
                        var featureId = Resolve(p!.FeatureId, p.FeatureRef, AiDraftItemKind.AddFeature, id => work.Features.Any(f => f.Id == id), "feature");
                        if (featureId is null) break;
                        int? pageId = null;
                        if (p.PageId is not null || !string.IsNullOrWhiteSpace(p.PageRef))
                        {
                            pageId = Resolve(p.PageId, p.PageRef, AiDraftItemKind.AddPage, id => work.Pages.Any(x => x.Id == id), "page");
                            if (pageId is null) break;
                        }
                        if (work.RoleAccess.Any(a => a.ProductRoleId == role.Id && a.ProductFeatureId == featureId && a.FeaturePageId == pageId))
                        {
                            Warn("DRAFT_ACCESS_EXISTS", $"Role '{role.RoleKey}' already has this access; the item changes nothing.");
                            break;
                        }
                        var row = new ProductRoleAccess
                        {
                            Id = nextId++,
                            ProductRoleId = role.Id,
                            ProductFeatureId = featureId.Value,
                            FeaturePageId = pageId,
                            CanEdit = p.CanEdit
                        };
                        work.RoleAccess.Add(row);
                        plan.Changes.Add(new(item, row, null, 0, null));
                        break;
                    }
                    case AiDraftItemKind.SetSaveConfig:
                    {
                        if (!TryRead<SaveConfigProposal>(item, out var p, out var err)) { Error("DRAFT_PAYLOAD_INVALID", err!); break; }
                        var sectionId = Resolve(p!.SectionId, p.SectionRef, AiDraftItemKind.AddSection, id => work.Sections.Any(x => x.Id == id), "section");
                        if (sectionId is null) break;
                        if (!CheckSaveConfig(p.SaveConfigJson, out var problem)) { Error("DRAFT_SAVECONFIG_INVALID", problem!); break; }
                        work.Sections.First(s => s.Id == sectionId).SaveConfigJson = p.SaveConfigJson;
                        plan.Changes.Add(new(item, null, "section", sectionId.Value, p.SaveConfigJson));
                        break;
                    }
                    case AiDraftItemKind.SetWorkflow:
                    {
                        if (!TryRead<WorkflowProposal>(item, out var p, out var err)) { Error("DRAFT_PAYLOAD_INVALID", err!); break; }
                        if (!IsJsonObject(p!.WorkflowJson, out var bad)) { Error("DRAFT_JSON_INVALID", $"WorkflowJson must be a JSON object: {bad}"); break; }
                        var target = p.Target?.Trim().ToLowerInvariant();
                        int? id = target switch
                        {
                            "feature" => p.Id is int f && work.Features.Any(x => x.Id == f) ? f : Fail($"The product has no feature {p.Id}."),
                            "page" => Resolve(p.Id, p.Ref, AiDraftItemKind.AddPage, x => work.Pages.Any(pg => pg.Id == x), "page"),
                            "section" => Resolve(p.Id, p.Ref, AiDraftItemKind.AddSection, x => work.Sections.Any(s => s.Id == x), "section"),
                            _ => Fail($"Target '{p.Target}' must be feature, page or section.")
                        };
                        if (id is null) break;
                        switch (target)
                        {
                            case "feature": work.Features.First(x => x.Id == id).WorkflowJson = p.WorkflowJson; break;
                            case "page": work.Pages.First(x => x.Id == id).WorkflowJson = p.WorkflowJson; break;
                            default: work.Sections.First(x => x.Id == id).WorkflowJson = p.WorkflowJson; break;
                        }
                        plan.Changes.Add(new(item, null, target, id.Value, p.WorkflowJson));
                        break;

                        int? Fail(string message) { Error("DRAFT_TARGET_UNKNOWN", message); return null; }
                    }
                    case AiDraftItemKind.AddEntityProperty:
                    {
                        if (!TryRead<EntityPropertyProposal>(item, out var p, out var err)) { Error("DRAFT_PAYLOAD_INVALID", err!); break; }
                        var entity = work.Entities.FirstOrDefault(e => string.Equals(e.EntityName, p!.EntityName, StringComparison.OrdinalIgnoreCase));
                        if (entity is null) { Error("DRAFT_ENTITY_UNKNOWN", $"No entity '{p!.EntityName}' in the code builder. New tables are made there by a person."); break; }
                        if (Missing(p!.PropertyName) || !char.IsLetter(p.PropertyName[0]) || !p.PropertyName.All(char.IsLetterOrDigit))
                        {
                            Error("DRAFT_PAYLOAD_INVALID", $"'{p.PropertyName}' is not a valid property name (letters and digits, starting with a letter).");
                            break;
                        }
                        if (work.EntityProperties.Any(x => x.EntityMetaModelId == entity.Id && string.Equals(x.PropertyName, p.PropertyName, StringComparison.OrdinalIgnoreCase)))
                        {
                            Error("DRAFT_PROPERTY_EXISTS", $"'{entity.EntityName}' already has '{p.PropertyName}'.");
                            break;
                        }
                        if (!PropertyTypes.Contains((p.PropertyType ?? string.Empty).TrimEnd('?')))
                        {
                            Error("DRAFT_PAYLOAD_INVALID", $"'{p.PropertyType}' is not a supported type ({string.Join(", ", PropertyTypes)}).");
                            break;
                        }
                        Warn("DRAFT_NEEDS_CODE_BUILDER",
                            $"New column {entity.EntityName}.{p.PropertyName} ({p.PropertyType}) must be entered in the code builder and deployed before fields bound to it save.");
                        plan.Changes.Add(new(item, null, null, entity.Id, null));
                        break;
                    }
                    default:
                        Error("DRAFT_PAYLOAD_INVALID", $"Unknown item kind {item.Kind}.");
                        break;
                }
            }

            // Publish validation: report what the draft adds on top of what the product already has.
            var before = validator.Validate(productId, current);
            var after = validator.Validate(productId, work);
            var knownErrors = before.Errors.Select(Key).ToHashSet();
            var knownWarnings = before.Warnings.Select(Key).ToHashSet();
            plan.Errors.AddRange(after.Errors.Where(e => !knownErrors.Contains(Key(e))).Select(e => Rename(e, tempPaths)));
            plan.Warnings.AddRange(after.Warnings.Where(w => !knownWarnings.Contains(Key(w))).Select(w => Rename(w, tempPaths)));
            return plan;
        }

        private static bool IsListView(string? workflowJson) =>
            !string.IsNullOrWhiteSpace(workflowJson) && System.Text.RegularExpressions.Regex.IsMatch(workflowJson, "\"bindAs\"\\s*:\\s*\"list\"");

        private static string Key(PublishIssue i) => $"{i.Code}|{i.Path}|{i.Message}";

        /// <summary>Names rows the draft adds by their item ("item:3"); paths can list several rows, comma-separated.</summary>
        private static PublishIssue Rename(PublishIssue issue, Dictionary<string, string> tempPaths) =>
            issue with { Path = string.Join(",", issue.Path.Split(',').Select(p => tempPaths.GetValueOrDefault(p.Trim(), p))) };

        private static ApplicationContextSnapshotPayload Clone(ApplicationContextSnapshotPayload payload) =>
            JsonSerializer.Deserialize<ApplicationContextSnapshotPayload>(SnapshotHasher.Serialize(payload), SnapshotHasher.PayloadOptions)!;

        private static bool TryRead<T>(AiDraftItem item, out T? value, out string? error) where T : class
        {
            try
            {
                value = DraftJson.Read<T>(item.PayloadJson);
                error = null;
                return true;
            }
            catch (JsonException ex)
            {
                value = null;
                error = $"The {item.Kind} proposal could not be read: {ex.Message}";
                return false;
            }
        }

        private static bool Missing(params string?[] values) => values.Any(string.IsNullOrWhiteSpace);

        private static bool IsJson(string? json, out string? error)
        {
            error = null;
            if (string.IsNullOrWhiteSpace(json)) return true;
            try { using var _ = JsonDocument.Parse(json); return true; }
            catch (JsonException ex) { error = ex.Message; return false; }
        }

        private static bool IsJsonObject(string? json, out string? error)
        {
            error = "empty";
            if (string.IsNullOrWhiteSpace(json)) return false;
            try
            {
                using var doc = JsonDocument.Parse(json);
                error = doc.RootElement.ValueKind == JsonValueKind.Object ? null : "not an object";
                return error is null;
            }
            catch (JsonException ex) { error = ex.Message; return false; }
        }

        /// <summary>A save config is an object; external mode needs a url.</summary>
        private static bool CheckSaveConfig(string? json, out string? problem)
        {
            if (!IsJsonObject(json, out var bad)) { problem = $"SaveConfigJson must be a JSON object: {bad}"; return false; }
            using var doc = JsonDocument.Parse(json!);
            var root = doc.RootElement;
            string? Get(string name) =>
                root.EnumerateObject().FirstOrDefault(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)) is { Value.ValueKind: JsonValueKind.String } prop
                    ? prop.Value.GetString()
                    : null;
            if (string.Equals(Get("mode"), "external", StringComparison.OrdinalIgnoreCase) && string.IsNullOrWhiteSpace(Get("url")))
            {
                problem = "An external save config needs a url.";
                return false;
            }
            problem = null;
            return true;
        }
    }
}
