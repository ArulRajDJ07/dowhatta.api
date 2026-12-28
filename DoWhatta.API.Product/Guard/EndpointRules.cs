using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using DoWhatta.Platform.DTO.Runtime.Models;

namespace DoWhatta.API.Product.Guard
{
    /// <summary>One write the published metadata lets a page make: where it goes and which page and fields it belongs to.</summary>
    /// <param name="Template">The url as published, reduced to its path (e.g. "/api/product/partnertask/{id}"); the MCP tools use it to call the endpoint.</param>
    public sealed record EndpointRule(string Method, Regex Path, string PageKey, bool IsSave, IReadOnlyList<FieldDto> Fields, string? Template = null);

    /// <summary>
    /// Reads the write endpoints a snapshot declares: a page's or section's SaveConfigJson (url, editUrl) and the non-GET
    /// callApi actions and rowActions in WorkflowJson. A request is matched on method and path, with {param} and
    /// {{Row.id}} style placeholders standing for one path segment.
    /// </summary>
    public static class EndpointRules
    {
        /// <summary>The write endpoints a snapshot declares (POST, PUT, PATCH, DELETE).</summary>
        public static List<EndpointRule> Build(ApplicationContextSnapshotDto snapshot) => Build(snapshot, reads: false);

        /// <summary>The GET endpoints a snapshot declares (callApi actions in a page's or section's WorkflowJson).</summary>
        public static List<EndpointRule> BuildReads(ApplicationContextSnapshotDto snapshot) => Build(snapshot, reads: true);

        private static List<EndpointRule> Build(ApplicationContextSnapshotDto snapshot, bool reads)
        {
            var rules = new List<EndpointRule>();
            foreach (var page in snapshot.Features.SelectMany(f => f.Pages))
            {
                var pageFields = page.Sections.SelectMany(s => s.Fields).ToList();
                if (!reads) AddSave(rules, page.SaveConfigJson, page.Key, pageFields);
                AddWorkflow(rules, page.WorkflowJson, page.Key, pageFields, reads);
                foreach (var s in page.Sections)
                {
                    if (!reads) AddSave(rules, s.SaveConfigJson, page.Key, s.Fields);
                    AddWorkflow(rules, s.WorkflowJson, page.Key, s.Fields, reads);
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

        private static void AddWorkflow(List<EndpointRule> rules, string? json, string pageKey, IReadOnlyList<FieldDto> fields, bool reads)
        {
            if (Parse(json) is not { } o) return;
            if (o["events"] is JsonObject events)
                foreach (var (name, list) in events)
                    if (list is JsonArray actions)
                        foreach (var a in actions.OfType<JsonObject>())
                            if (string.Equals(Text(a, "action"), "callApi", StringComparison.OrdinalIgnoreCase))
                                Add(rules, Text(a, "url"), Text(a, "httpMethod") ?? Text(a, "method") ?? "GET", pageKey,
                                    name.StartsWith("OnSave", StringComparison.OrdinalIgnoreCase), fields, reads);
            if (!reads && o["rowActions"] is JsonArray rows)
                foreach (var r in rows.OfType<JsonObject>())
                    Add(rules, Text(r, "url"), Text(r, "httpMethod") ?? Text(r, "method") ?? "POST", pageKey, false, Array.Empty<FieldDto>(), reads);
        }

        // For reads a {placeholder} segment never stands for "GetAll": tasks/{id} must not open the whole list tasks/GetAll.
        private static void Add(List<EndpointRule> rules, string? url, string method, string pageKey, bool isSave, IReadOnlyList<FieldDto> fields, bool reads = false)
        {
            if (string.IsNullOrWhiteSpace(url) || method.Equals("GET", StringComparison.OrdinalIgnoreCase) == !reads) return;
            var path = url.Trim();
            // Only a full http(s) address is reduced to its path. On Linux "/api/x" also parses as an absolute (file) uri, and AbsolutePath would
            // percent-encode the {placeholders}, so the rule would never match.
            if (Uri.TryCreate(path, UriKind.Absolute, out var abs) && (abs.Scheme == Uri.UriSchemeHttp || abs.Scheme == Uri.UriSchemeHttps))
                path = Uri.UnescapeDataString(abs.AbsolutePath);
            path = path.Split('?')[0].Trim('/');
            var pattern = "^/?" + string.Join("/", path.Split('/').Select(seg =>
                seg.Contains('{') ? (reads ? "(?!GetAll(?:/|$))[^/]+" : "[^/]+") : Regex.Escape(seg))) + "/?$";
            rules.Add(new EndpointRule(method.ToUpperInvariant(), new Regex(pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant), pageKey, isSave, fields, "/" + path));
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
