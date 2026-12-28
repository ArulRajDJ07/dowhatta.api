using System.Text.Json;

namespace DoWhatta.Platform.DTO.Runtime.Metadata
{
    /// <summary>
    /// Runtime settings kept in Product.WorkflowJson, so they need no new column and travel in the publish payload
    /// as they are. Today only <c>roleLandingRoutes</c>: the route each role starts on, e.g.
    /// <c>{"roleLandingRoutes":{"FieldPartner":"home/field-partner","ApartmentPartner":"home/apartment-partner"}}</c>.
    /// Also <c>app</c>: product-wide settings for the shell, passed to the snapshot as <c>appSettings</c>, e.g.
    /// <c>{"app":{"footerLabels":false}}</c>. Other keys in the JSON are left alone.
    /// </summary>
    public static class ProductRuntimeConfig
    {
        public const string RoleLandingRoutesKey = "roleLandingRoutes";
        public const string AppKey = "app";

        /// <summary>
        /// The product's <c>app</c> object as a name to value map, for the snapshot's <c>appSettings</c>. Null when the JSON is
        /// missing, invalid, or has no non-empty <c>app</c> object, so snapshots of products without settings are unchanged.
        /// </summary>
        public static Dictionary<string, JsonElement>? AppSettings(string? productWorkflowJson)
        {
            if (string.IsNullOrWhiteSpace(productWorkflowJson)) return null;
            try
            {
                using var doc = JsonDocument.Parse(productWorkflowJson);
                if (doc.RootElement.ValueKind != JsonValueKind.Object) return null;
                foreach (var p in doc.RootElement.EnumerateObject())
                {
                    if (!string.Equals(p.Name, AppKey, StringComparison.OrdinalIgnoreCase) || p.Value.ValueKind != JsonValueKind.Object) continue;
                    var result = p.Value.EnumerateObject().ToDictionary(x => x.Name, x => x.Value.Clone(), StringComparer.Ordinal);
                    return result.Count == 0 ? null : result;
                }
            }
            catch (JsonException) { }
            return null;
        }

        /// <summary>Role key to route. Empty when the JSON is missing, invalid, or has no such object.</summary>
        public static Dictionary<string, string> RoleLandingRoutes(string? productWorkflowJson)
        {
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrWhiteSpace(productWorkflowJson)) return result;
            try
            {
                using var doc = JsonDocument.Parse(productWorkflowJson);
                if (doc.RootElement.ValueKind != JsonValueKind.Object) return result;
                foreach (var p in doc.RootElement.EnumerateObject())
                {
                    if (!string.Equals(p.Name, RoleLandingRoutesKey, StringComparison.OrdinalIgnoreCase) || p.Value.ValueKind != JsonValueKind.Object) continue;
                    foreach (var r in p.Value.EnumerateObject())
                        if (r.Value.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(r.Value.GetString()))
                            result[r.Name.Trim()] = r.Value.GetString()!.Trim();
                }
            }
            catch (JsonException) { }
            return result;
        }
    }
}
