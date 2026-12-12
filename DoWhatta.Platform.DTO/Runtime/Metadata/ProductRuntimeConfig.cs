using System.Text.Json;

namespace DoWhatta.Platform.DTO.Runtime.Metadata
{
    /// <summary>
    /// Runtime settings kept in Product.WorkflowJson, so they need no new column and travel in the publish payload
    /// as they are. Today only <c>roleLandingRoutes</c>: the route each role starts on, e.g.
    /// <c>{"roleLandingRoutes":{"FieldPartner":"home/field-partner","ApartmentPartner":"home/apartment-partner"}}</c>.
    /// Other keys in the JSON are left alone.
    /// </summary>
    public static class ProductRuntimeConfig
    {
        public const string RoleLandingRoutesKey = "roleLandingRoutes";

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
