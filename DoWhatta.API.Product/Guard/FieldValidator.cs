using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using DoWhatta.Platform.DTO.Runtime.Models;

namespace DoWhatta.API.Product.Guard
{
    /// <summary>
    /// Checks a posted JSON object against the published fields of a page: required (only for fields that are shown),
    /// ValidationRulesJson (minLength, maxLength, min, max, pattern/regex, email, phone) and the field type
    /// (number, date, time). Errors are keyed by EntityFieldName with plain messages meant for the user.
    /// </summary>
    public static class FieldValidator
    {
        private static readonly HashSet<string> NumberTypes = new(StringComparer.OrdinalIgnoreCase) { "Number", "Currency", "Decimal", "Integer", "Slider" };
        private static readonly HashSet<string> DateTypes = new(StringComparer.OrdinalIgnoreCase) { "Date", "DateTime" };
        private static readonly HashSet<string> NoInputTypes = new(StringComparer.OrdinalIgnoreCase) { "Label", "Button", "Image", "ProgressBar", "Link", "Divider", "Header" };
        private static readonly Regex Email = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);
        private static readonly Regex Phone = new(@"^\+?[\d\s\-()]{7,15}$", RegexOptions.Compiled);

        public static Dictionary<string, List<string>> Validate(IEnumerable<FieldDto> fields, JsonObject body)
        {
            var errors = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            void Add(string key, string message)
            {
                if (!errors.TryGetValue(key, out var list)) errors[key] = list = new();
                list.Add(message);
            }

            foreach (var f in fields)
            {
                var key = f.EntityFieldName;
                if (string.IsNullOrWhiteSpace(key) || f.IsReadOnly || !f.IsVisible && string.IsNullOrWhiteSpace(f.RenderConditionExpression)) continue;
                if (!string.IsNullOrWhiteSpace(f.FieldType) && NoInputTypes.Contains(f.FieldType)) continue;

                // A field its condition hides is not asked for. A condition we cannot read skips the rules, never blocks.
                var shown = ConditionEvaluator.Evaluate(f.RenderConditionExpression, body);
                if (shown != true) continue;

                var label = string.IsNullOrWhiteSpace(f.Name) ? key : f.Name!;
                var node = body.FirstOrDefault(kv => string.Equals(kv.Key, key, StringComparison.OrdinalIgnoreCase)).Value;
                var text = AsText(node);

                if (string.IsNullOrWhiteSpace(text))
                {
                    if (f.IsRequired) Add(key, RequiredMessage(f.FieldType, label));
                    continue;
                }

                var type = f.FieldType ?? string.Empty;
                double? number = null;
                if (NumberTypes.Contains(type))
                {
                    if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var d))
                    { Add(key, $"{label} must be a number"); continue; }
                    number = d;
                }
                else if (DateTypes.Contains(type) && !DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out _))
                { Add(key, $"{label} must be a valid date"); continue; }
                else if (type.Equals("Time", StringComparison.OrdinalIgnoreCase) && !TimeSpan.TryParse(text, CultureInfo.InvariantCulture, out _))
                { Add(key, $"{label} must be a valid time"); continue; }

                if (type.Equals("Email", StringComparison.OrdinalIgnoreCase) && !Email.IsMatch(text)) Add(key, "Enter a valid email address");
                if (type.Equals("Telephone", StringComparison.OrdinalIgnoreCase) && !Phone.IsMatch(text)) Add(key, "Enter a valid phone number");

                if (string.IsNullOrWhiteSpace(f.ValidationRulesJson)) continue;
                JsonObject? rules;
                try { rules = JsonNode.Parse(f.ValidationRulesJson) as JsonObject; } catch (JsonException) { continue; }
                if (rules is null) continue;

                if (Num(rules, "minLength") is { } minL && text.Length < minL) Add(key, $"{label} must be at least {minL:0} characters");
                if (Num(rules, "maxLength") is { } maxL && text.Length > maxL) Add(key, $"{label} must be at most {maxL:0} characters");
                if (number is { } n)
                {
                    if (Num(rules, "min") is { } min && n < min) Add(key, $"{label} must be at least {min:0.##}");
                    if (Num(rules, "max") is { } max && n > max) Add(key, $"{label} must be at most {max:0.##}");
                }
                if ((Str(rules, "pattern") ?? Str(rules, "regex")) is { } pattern && SafeNoMatch(pattern, text)) Add(key, Str(rules, "message") ?? $"{label} is not in the expected format");
                if (Flag(rules, "email") && !Email.IsMatch(text)) Add(key, "Enter a valid email address");
                if (Flag(rules, "phone") && !Phone.IsMatch(text)) Add(key, "Enter a valid phone number");
            }
            return errors;
        }

        private static readonly string[] LeadingVerbs = { "select ", "choose ", "enter ", "upload ", "pick " };
        private static readonly HashSet<string> ChoiceTypes = new(StringComparer.OrdinalIgnoreCase)
            { "RadioButton", "DropDown", "Select", "MultiSelect", "ComboBox", "Dropdown" };

        /// <summary>"Enter title", "Select vehicle", "Upload photo": the verb fits the field and a label that already starts with one isn't doubled.</summary>
        private static string RequiredMessage(string? fieldType, string label)
        {
            var name = label.Trim();
            var lower = name.ToLowerInvariant();
            var verb = fieldType is not null && ChoiceTypes.Contains(fieldType) ? "Select"
                     : fieldType is not null && fieldType.Contains("Upload", StringComparison.OrdinalIgnoreCase) ? "Upload"
                     : "Enter";
            var lead = LeadingVerbs.FirstOrDefault(v => lower.StartsWith(v, StringComparison.Ordinal));
            if (lead is not null) { verb = char.ToUpperInvariant(lead[0]) + lead[1..^1]; lower = lower[lead.Length..]; }
            return $"{verb} {lower}";
        }

        private static bool SafeNoMatch(string pattern, string text)
        {
            try { return !Regex.IsMatch(text, pattern, RegexOptions.None, TimeSpan.FromMilliseconds(200)); }
            catch (ArgumentException) { return false; }       // a bad pattern in the metadata must not block users
            catch (RegexMatchTimeoutException) { return false; }
        }

        private static string? AsText(JsonNode? n) => n switch
        {
            null => null,
            JsonValue v => v.TryGetValue<string>(out var s) ? s : v.ToString(),
            JsonArray a => a.Count == 0 ? null : a.ToJsonString(),
            _ => n.ToJsonString()
        };

        private static double? Num(JsonObject o, string key) => o.TryGetPropertyValue(key, out var v) && v is JsonValue jv
            && (jv.TryGetValue<double>(out var d) || double.TryParse(jv.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out d)) ? d : null;
        private static string? Str(JsonObject o, string key) => o.TryGetPropertyValue(key, out var v) && v is JsonValue jv && jv.TryGetValue<string>(out var s) ? s : null;
        private static bool Flag(JsonObject o, string key) => o.TryGetPropertyValue(key, out var v) && v is JsonValue jv && jv.TryGetValue<bool>(out var b) && b;
    }
}
