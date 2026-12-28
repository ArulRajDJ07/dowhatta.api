using System.Text.Json;
using System.Text.Json.Serialization;
using DoWhatta.API.Studio.Publishing.Models;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Studio.AiBuilder
{
    /// <summary>
    /// The product as the AI builder sees it: ids, names, bindings, save configs and the code-builder entities,
    /// without audit columns or rows the runtime ignores. Ordered by id so the text is stable and the prompt cache hits.
    /// </summary>
    public static class ProductContext
    {
        private static readonly JsonSerializerOptions Options = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            WriteIndented = false
        };

        public static string Build(ApplicationContextSnapshotPayload p)
        {
            var features = p.Features.Where(f => f.IsActive).OrderBy(f => f.Id).ToList();
            var featureIds = features.Select(f => f.Id).ToHashSet();
            var pages = p.Pages.Where(x => x.IsActive && featureIds.Contains(x.ProductFeatureId)).OrderBy(x => x.Id).ToList();
            var pageIds = pages.Select(x => x.Id).ToHashSet();
            var sections = p.Sections.Where(s => s.IsActive && pageIds.Contains(s.FeaturePageId)).OrderBy(s => s.Id).ToList();
            var sectionIds = sections.Select(s => s.Id).ToHashSet();
            var propertiesByEntity = p.EntityProperties.ToLookup(x => x.EntityMetaModelId);

            var context = new
            {
                product = new { id = p.Product?.Id, name = p.Product?.Name, code = p.Product?.Code },
                features = features.Select(f => new { f.Id, code = f.FeatureCode, name = f.FeatureName, defaultRoute = f.DefaultRoute, order = f.FeatureOrder, workflowJson = f.WorkflowJson }),
                pages = pages.Select(x => new { x.Id, featureId = x.ProductFeatureId, title = x.PageTitle, x.Slug, x.EntityName, x.ShowInMenu, x.DisplayOrder, workflowJson = x.WorkflowJson }),
                sections = sections.Select(s => new { s.Id, pageId = s.FeaturePageId, title = s.PageTitle, s.EntityName, s.DisplayOrder, s.LayoutTemplate, saveConfigJson = s.SaveConfigJson, workflowJson = s.WorkflowJson }),
                fields = p.Fields.Where(f => f.IsActive && sectionIds.Contains(f.PageSectionId)).OrderBy(f => f.Id)
                    .Select(f => new { f.Id, sectionId = f.PageSectionId, label = f.FieldName, f.EntityFieldName, fieldType = f.FieldType.ToString(), f.IsRequired, f.DisplayOrder }),
                menus = p.Navigation.Where(n => n.IsActive).OrderBy(n => n.Id)
                    .Select(n => new { n.Id, n.Name, type = n.NavigationType.ToString(), n.Route, platform = n.Platform.ToString(), n.ParentId, featureId = n.ProductFeatureId, pageId = n.FeaturePageId, n.DisplayOrder }),
                roles = p.Roles.Where(r => !r.IsDeleted).OrderBy(r => r.Id).Select(r => new { r.Id, roleKey = r.RoleKey, name = r.Name }),
                roleAccess = p.RoleAccess.OrderBy(a => a.Id).Select(a => new { roleId = a.ProductRoleId, featureId = a.ProductFeatureId, pageId = a.FeaturePageId, a.CanEdit }),
                entities = p.Entities.OrderBy(e => e.Id).Select(e => new
                {
                    name = e.EntityName,
                    table = e.TableName,
                    database = e.DatabaseMarker,
                    properties = propertiesByEntity[e.Id].OrderBy(x => x.Id).Select(x => $"{x.PropertyName}:{x.PropertyType}{(x.IsRequired ? "" : "?")}")
                }),
                fieldTypes = Enum.GetNames<PageFieldType>()
            };
            return JsonSerializer.Serialize(context, Options);
        }
    }
}
