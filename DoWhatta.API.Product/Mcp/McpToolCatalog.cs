using System.Security.Claims;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using DoWhatta.API.Product.Guard;
using DoWhatta.Platform.DTO.Runtime.Models;

namespace DoWhatta.API.Product.Mcp
{
    public enum McpToolKind { Read, Save, Action, Lookup }

    /// <summary>
    /// One tool an agent may call: an endpoint that a published page declares and the caller's roles allow.
    /// <see cref="Fields"/> are the page's published fields; the body is checked against them before confirmation and again by the write guard.
    /// </summary>
    public sealed record McpToolSpec(
        string Name, string Description, McpToolKind Kind, string Method, string PathTemplate, IReadOnlyList<string> PathParams,
        IReadOnlyList<FieldDto> Fields, string PageKey, JsonObject InputSchema, string? PageName = null)
    {
        public bool IsWrite => Kind is McpToolKind.Save or McpToolKind.Action;
        public bool IsDelete => string.Equals(Method, "DELETE", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Builds the agent's tools from the published snapshot, so they work for every product and never need to be written by hand:
    ///  - a save of a page (POST/PUT) becomes a tool with the page's fields as input;
    ///  - a row action (approve, mark done...) becomes a tool with its path parameters as input;
    ///  - a GET the page loads becomes a read tool.
    /// A tool exists only when the caller's roles may use that page (same check as the write and read guards). The server still runs every guard on the call.
    /// </summary>
    public static class McpToolCatalog
    {
        public const string ConfirmationArgument = "confirmationToken";
        private const string ApiPrefix = "/api/product/";
        private static readonly Regex Placeholder = new(@"\{\{?\s*(?:Row\.)?([A-Za-z_][A-Za-z0-9_]*)\s*\}\}?", RegexOptions.Compiled);
        private static readonly HashSet<string> NoInputTypes = new(StringComparer.OrdinalIgnoreCase)
            { "Label", "Button", "Image", "ProgressBar", "Link", "Divider", "Header", "Password", "FileUpload", "ImageUpload" };
        private static readonly HashSet<string> NumberTypes = new(StringComparer.OrdinalIgnoreCase) { "Number", "Currency", "Decimal", "Integer", "Slider" };
        private static readonly HashSet<string> BoolTypes = new(StringComparer.OrdinalIgnoreCase) { "ToggleSwitch", "CheckBoxSingleSelect" };

        public static List<McpToolSpec> Build(ApplicationContextSnapshotDto snapshot, ClaimsPrincipal user, McpOptions options)
        {
            var pages = snapshot.Features.SelectMany(f => f.Pages).ToDictionary(p => p.Key, p => p, StringComparer.OrdinalIgnoreCase);
            var tools = new List<McpToolSpec>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            bool Usable(EndpointRule r, bool asWrite)
            {
                if (r.Template is null || !r.Template.StartsWith(ApiPrefix, StringComparison.OrdinalIgnoreCase)) return false;
                if (!pages.TryGetValue(r.PageKey, out var page)) return false;
                if (options.AllowedPages.Count > 0 && !options.AllowedPages.Contains(r.PageKey, StringComparer.OrdinalIgnoreCase)) return false;
                if (page.AllowedRoles.Count == 0 && !options.IncludeOpenPages) return false;
                // The same decision the guards make: a save needs page.{key}.edit, anything else page.{key}.view.
                return WriteGuardFilter.CanDo(snapshot, user, r with { IsSave = asWrite && r.IsSave });
            }

            foreach (var rule in EndpointRules.Build(snapshot))
            {
                if (!Usable(rule, true) || !seen.Add($"{rule.Method} {rule.Template}")) continue;
                tools.Add(WriteTool(rule, pages[rule.PageKey], Unique(names, rule)));
            }
            foreach (var rule in EndpointRules.BuildReads(snapshot))
            {
                if (!Usable(rule, false) || !seen.Add($"GET {rule.Template}")) continue;
                tools.Add(ReadTool(rule, pages[rule.PageKey], Unique(names, rule)));
            }

            var lookups = tools.Where(t => t.Kind == McpToolKind.Save).SelectMany(t => t.Fields)
                .Select(f => f.OptionsSource?.Lookup).Where(l => !string.IsNullOrWhiteSpace(l))
                .Select(l => l!).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(l => l).ToList();
            if (lookups.Count > 0 && names.Add("lookup_options"))
                tools.Add(LookupTool(lookups));
            return tools;
        }

        private static McpToolSpec WriteTool(EndpointRule rule, PageDto page, string name)
        {
            var pathParams = PathParams(rule.Template!);
            var props = new JsonObject();
            var required = new JsonArray();
            AddPathParams(props, required, pathParams);
            var fields = rule.IsSave ? rule.Fields : Array.Empty<FieldDto>();
            foreach (var f in fields.Where(IsInput).OrderBy(f => f.DisplayOrder))
            {
                if (props.ContainsKey(f.EntityFieldName!)) continue;
                props[f.EntityFieldName!] = FieldSchema(f);
                if (f.IsRequired && string.IsNullOrWhiteSpace(f.RenderConditionExpression)) required.Add(f.EntityFieldName!);
            }
            props[McpToolCatalog.ConfirmationArgument] = new JsonObject
            {
                ["type"] = "string",
                ["description"] = "Leave out on the first call: the tool answers with a preview and a token. Show the preview to the user, and only after they agree call again with the same values and this token."
            };

            var kind = rule.IsSave ? McpToolKind.Save : McpToolKind.Action;
            var verb = rule.Method switch { "POST" when rule.IsSave => "Creates or saves", "PUT" or "PATCH" => "Changes", "DELETE" => "Deletes", _ => "Runs" };
            var description = $"{verb} through the \"{page.Name}\" page ({rule.Method} {rule.Template}). Changes data: always preview first and get the user's agreement before confirming.";
            return new McpToolSpec(name, description, kind, rule.Method, rule.Template!, pathParams, fields, rule.PageKey, Schema(props, required), page.Name);
        }

        private static McpToolSpec ReadTool(EndpointRule rule, PageDto page, string name)
        {
            var pathParams = PathParams(rule.Template!);
            var props = new JsonObject();
            var required = new JsonArray();
            AddPathParams(props, required, pathParams);
            return new McpToolSpec(name, $"Reads what the \"{page.Name}\" page shows (GET {rule.Template}). Does not change anything.",
                McpToolKind.Read, "GET", rule.Template!, pathParams, Array.Empty<FieldDto>(), rule.PageKey, Schema(props, required), page.Name);
        }

        private static McpToolSpec LookupTool(List<string> lookups)
        {
            var props = new JsonObject
            {
                ["name"] = new JsonObject
                {
                    ["type"] = "string",
                    ["enum"] = new JsonArray(lookups.Select(l => (JsonNode)JsonValue.Create(l)!).ToArray()),
                    ["description"] = "Which list of choices to read."
                }
            };
            return new McpToolSpec("lookup_options",
                "Lists the choices the caller may pick for a field that points at another record (for example an apartment id). Use it to find the id to send.",
                McpToolKind.Lookup, "GET", ApiPrefix + "lookups/{name}", new[] { "name" }, Array.Empty<FieldDto>(), "",
                Schema(props, new JsonArray("name")));
        }

        private static bool IsInput(FieldDto f) =>
            !string.IsNullOrWhiteSpace(f.EntityFieldName) && !f.IsReadOnly && (f.IsVisible || !string.IsNullOrWhiteSpace(f.RenderConditionExpression))
            && !(f.FieldType is not null && NoInputTypes.Contains(f.FieldType));

        private static JsonObject FieldSchema(FieldDto f)
        {
            var type = f.FieldType ?? "";
            var schema = new JsonObject { ["type"] = NumberTypes.Contains(type) ? "number" : BoolTypes.Contains(type) ? "boolean" : "string" };
            var text = new List<string>();
            text.Add(string.IsNullOrWhiteSpace(f.Name) ? f.EntityFieldName! : f.Name!);
            if (!string.IsNullOrWhiteSpace(f.Tooltip)) text.Add(f.Tooltip!);
            if (!string.IsNullOrWhiteSpace(f.RenderConditionExpression)) text.Add($"Only asked when {f.RenderConditionExpression}.");
            if (type.Equals("Date", StringComparison.OrdinalIgnoreCase)) schema["format"] = "date";
            if (type.Equals("DateTime", StringComparison.OrdinalIgnoreCase)) schema["format"] = "date-time";
            if (f.Options is { Count: > 0 } && schema["type"]!.GetValue<string>() == "string"
                && !type.Equals("MultiSelect", StringComparison.OrdinalIgnoreCase) && !type.Equals("CheckBoxMultiSelect", StringComparison.OrdinalIgnoreCase)
                && !f.Options.Any(o => o.FreeText == true))
                schema["enum"] = new JsonArray(f.Options.Select(o => (JsonNode)JsonValue.Create(o.Value)!).ToArray());
            else if (f.Options is { Count: > 0 })
                text.Add("Choices: " + string.Join(", ", f.Options.Select(o => o.Value)) + ".");
            if (!string.IsNullOrWhiteSpace(f.OptionsSource?.Lookup))
                text.Add($"The id of a record: read the choices with lookup_options (name \"{f.OptionsSource!.Lookup}\").");
            schema["description"] = string.Join(" ", text);
            return schema;
        }

        private static void AddPathParams(JsonObject props, JsonArray required, IReadOnlyList<string> pathParams)
        {
            foreach (var p in pathParams)
            {
                props[p] = new JsonObject { ["type"] = "string", ["description"] = $"The {p} of the record, in the path." };
                required.Add(p);
            }
        }

        public static List<string> PathParams(string template) =>
            Placeholder.Matches(template).Select(m => m.Groups[1].Value).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        /// <summary>Puts the path arguments into the template. Each value must be one safe path segment, so a model cannot steer the call to another endpoint.</summary>
        public static string? FillPath(string template, IReadOnlyDictionary<string, string> values, out string? error)
        {
            error = null;
            string? bad = null;
            var path = Placeholder.Replace(template, m =>
            {
                var key = m.Groups[1].Value;
                if (!values.TryGetValue(key, out var v) || string.IsNullOrWhiteSpace(v) || !Regex.IsMatch(v, @"^[A-Za-z0-9_\-\.]{1,64}$") || v is "." or "..")
                { bad ??= key; return ""; }
                return Uri.EscapeDataString(v);
            });
            if (bad is not null) { error = $"\"{bad}\" is missing or not a valid id."; return null; }
            return path;
        }

        private static JsonObject Schema(JsonObject props, JsonArray required)
        {
            var s = new JsonObject { ["type"] = "object", ["properties"] = props };
            if (required.Count > 0) s["required"] = required;
            s["additionalProperties"] = false;
            return s;
        }

        private static string Unique(HashSet<string> names, EndpointRule rule)
        {
            var kind = rule.Method == "GET" ? "read" : rule.Method == "DELETE" ? "delete" : rule.IsSave ? (rule.Method == "POST" ? "save" : "update") : rule.Method.ToLowerInvariant();
            var stem = Regex.Replace(rule.PageKey, "[^A-Za-z0-9]+", "_").Trim('_').ToLowerInvariant();
            var name = $"{stem}_{kind}";
            if (name.Length > 56) name = name[..56];
            var candidate = name;
            for (var i = 2; !names.Add(candidate); i++) candidate = $"{name}_{i}";
            return candidate;
        }
    }
}
