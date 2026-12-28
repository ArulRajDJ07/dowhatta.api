using System.Text.Json;
using DoWhatta.Platform.DTO.Runtime.Models;

namespace DoWhatta.Platform.DTO.Runtime.Metadata
{
    /// <summary>What a field's OptionsJson says: fixed choices, a source to load them from, or nothing usable.</summary>
    public sealed record FieldOptionsRead(List<FieldOptionDto>? Options, FieldOptionsSourceDto? Source, string? Problem);

    /// <summary>
    /// Reads PageField.OptionsJson. Three shapes are accepted:
    /// <list type="bullet">
    /// <item><c>["Bike","No Vehicle"]</c>: each string is both value and text;</item>
    /// <item><c>[{"value":"FieldPartner","text":"Field Partner"}]</c> ("label" is read as text when "text" is missing);</item>
    /// <item><c>{"icon":"fas fa-camera","accept":"image/*","hint":"Clear photo required"}</c>: look of a file field, no choices;</item>
    /// <item>choice objects may also carry <c>description</c>, <c>icon</c>, <c>freeText</c> and <c>placeholder</c>;</item>
    /// <item><c>{"lookup":"apartments"}</c> or <c>{"url":"/api/product/...","valueField":"id","textField":"name"}</c>:
    /// load the choices at run time. A lookup name becomes <c>/api/product/lookups/{name}</c>.</item>
    /// </list>
    /// </summary>
    public static class FieldOptionsReader
    {
        public const string LookupUrlPrefix = "/api/product/lookups/";

        public static FieldOptionsRead Read(string? optionsJson)
        {
            if (string.IsNullOrWhiteSpace(optionsJson)) return new(null, null, null);

            JsonDocument doc;
            try { doc = JsonDocument.Parse(optionsJson); }
            catch (JsonException) { return new(null, null, "OptionsJson is not valid JSON."); }

            using (doc)
            {
                var root = doc.RootElement;
                if (root.ValueKind == JsonValueKind.Array) return ReadList(root);
                if (root.ValueKind == JsonValueKind.Object) return ReadSource(root);
                return new(null, null, "OptionsJson must be a list of choices or an object naming a source.");
            }
        }

        private static FieldOptionsRead ReadList(JsonElement root)
        {
            var options = new List<FieldOptionDto>();
            foreach (var item in root.EnumerateArray())
            {
                switch (item.ValueKind)
                {
                    case JsonValueKind.String:
                    case JsonValueKind.Number:
                        var v = Text(item)!;
                        options.Add(new FieldOptionDto { Value = v, Text = v });
                        break;
                    case JsonValueKind.Object:
                        var value = Text(Prop(item, "value"));
                        var text = Text(Prop(item, "text")) ?? Text(Prop(item, "label")) ?? value;
                        if (value is null) return new(null, null, "Every choice object needs a \"value\".");
                        options.Add(new FieldOptionDto
                        {
                            Value = value,
                            Text = text!,
                            Description = Text(Prop(item, "description")),
                            Icon = Text(Prop(item, "icon")),
                            FreeText = Prop(item, "freeText") is { ValueKind: JsonValueKind.True or JsonValueKind.False } ft ? ft.GetBoolean() : null,
                            Placeholder = Text(Prop(item, "placeholder"))
                        });
                        break;
                    default:
                        return new(null, null, "Choices must be strings, numbers or {\"value\",\"text\"} objects.");
                }
            }
            return new(options, null, null);
        }

        private static FieldOptionsRead ReadSource(JsonElement root)
        {
            var lookup = Text(Prop(root, "lookup"));
            var url = Text(Prop(root, "url"));
            if (string.IsNullOrWhiteSpace(url) && !string.IsNullOrWhiteSpace(lookup))
                url = LookupUrlPrefix + lookup.Trim();
            if (string.IsNullOrWhiteSpace(url))
            {
                // A file field keeps its look here ({"icon":..,"accept":..,"hint":..}): not a source, not a mistake.
                if (Prop(root, "icon") is not null || Prop(root, "accept") is not null || Prop(root, "hint") is not null)
                    return new(null, null, null);
                return new(null, null, "An options source needs \"lookup\" or \"url\".");
            }

            return new(null, new FieldOptionsSourceDto
            {
                Lookup = string.IsNullOrWhiteSpace(lookup) ? null : lookup.Trim(),
                Url = url.Trim(),
                ValueField = Text(Prop(root, "valueField")) ?? "value",
                TextField = Text(Prop(root, "textField")) ?? "text"
            }, null);
        }

        private static JsonElement? Prop(JsonElement obj, string name)
        {
            foreach (var p in obj.EnumerateObject())
                if (string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)) return p.Value;
            return null;
        }

        private static string? Text(JsonElement? e) => e?.ValueKind switch
        {
            JsonValueKind.String => e.Value.GetString(),
            JsonValueKind.Number => e.Value.GetRawText(),
            JsonValueKind.True => "true",
            JsonValueKind.False => "false",
            _ => null
        };
    }
}
