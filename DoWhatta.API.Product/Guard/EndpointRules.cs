using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using DoWhatta.Platform.DTO.Runtime.Models;

namespace DoWhatta.API.Product.Guard
{
    /// <summary>One write the published metadata lets a page make: where it goes and which page and fields it belongs to.</summary>
    public sealed record EndpointRule(string Method, Regex Path, string PageKey, bool IsSave, IReadOnlyList<FieldDto> Fields);

    /// <summary>
    /// Reads the write endpoints a snapshot declares: a page's or section's SaveConfigJson (url, editUrl) and the non-GET
    /// callApi actions and rowActions in WorkflowJson. A request is matched on method and path, with {param} and
    /// {{Row.id}} style placeholders standing for one path segment.
    /// </summary>
    public static class EndpointRules
    {
        public static List<EndpointRule> Build(ApplicationContextSnapshotDto snapshot)
        {
            var rules = new List<EndpointRule>();
            foreach (var page in snapshot.Features.SelectMany(f => f.Pages))
            {
                var pageFields = page.Sections.SelectMany(s => s.Fields).ToList();
                AddSave(rules, page.SaveConfigJson, page.Key, pageFields);
                AddWorkflow(rules, page.WorkflowJson, page.Key, pageFields);
                foreach (var s in page.Sections)
                {
                    AddSave(rules, s.SaveConfigJson, page.Key, s.Fields);
                    AddWorkflow(rules, s.WorkflowJson, page.Key, s.Fields);
                }
            }
            return rules;
        }

        public static IEnumerable<EndpointRule> Match(IEnumerable<EndpointRule> rules, string method, string path) =>
            rules.Where(r => string.Equals(r.Method, method, StringComparison.OrdinalIgnoreCase) && r.Path.IsMatch(path));

        private static void AddSave(List<EndpointRule> rules, string? json, string pageKey, IReadOnlyList<FieldDto> fields)
        {
            if (Parse(json) is not { } o) return;
            Add(rules, Text(o, "url"), Text(o, "method") ?? Text(o, "httpMethod") ?? "POST", pageKey, true, fields);
            Add(rules, Text(o, "editUrl"), Text(o, "editMethod") ?? "PUT", pageKey, true, fields);
        }

        private static void AddWorkflow(List<EndpointRule> rules, string? json, string pageKey, IReadOnlyList<FieldDto> fields)
        {
            if (Parse(json) is not { } o) return;
            if (o["events"] is JsonObject events)
                foreach (var (name, list) in events)
                    if (list is JsonArray actions)
                        foreach (var a in actions.OfType<JsonObject>())
                            if (string.Equals(Text(a, "action"), "callApi", StringComparison.OrdinalIgnoreCase))
                                Add(rules, Text(a, "url"), Text(a, "httpMethod") ?? Text(a, "method") ?? "GET", pageKey,
                                    name.StartsWith("OnSave", StringComparison.OrdinalIgnoreCase), fields);
            if (o["rowActions"] is JsonArray rows)
                foreach (var r in rows.OfType<JsonObject>())
                    Add(rules, Text(r, "url"), Text(r, "httpMethod") ?? Text(r, "method") ?? "POST", pageKey, false, Array.Empty<FieldDto>());
        }

        private static void Add(List<EndpointRule> rules, string? url, string method, string pageKey, bool isSave, IReadOnlyList<FieldDto> fields)
        {
            if (string.IsNullOrWhiteSpace(url) || method.Equals("GET", StringComparison.OrdinalIgnoreCase)) return;
            var path = url.Trim();
            if (Uri.TryCreate(path, UriKind.Absolute, out var abs)) path = abs.AbsolutePath;
            path = path.Split('?')[0].Trim('/');
            var pattern = "^/?" + string.Join("/", path.Split('/').Select(seg =>
                seg.Contains('{') ? "[^/]+" : Regex.Escape(seg))) + "/?$";
            rules.Add(new EndpointRule(method.ToUpperInvariant(), new Regex(pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant), pageKey, isSave, fields));
        }

        private static JsonObject? Parse(string? json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            try { return JsonNode.Parse(json) as JsonObject; } catch (System.Text.Json.JsonException) { return null; }
        }

        private static string? Text(JsonObject o, string key) =>
            o.FirstOrDefault(kv => string.Equals(kv.Key, key, StringComparison.OrdinalIgnoreCase)).Value is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;
    }
}
