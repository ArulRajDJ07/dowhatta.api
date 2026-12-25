using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace DoWhatta.API.Product.Chat
{
    /// <summary>
    /// A scripted stand-in for the model (Chat:Provider = Fake): no key, no network, same loop. It answers a few plain phrases by picking the matching
    /// tool and summarising what comes back. For tests and screenshots only; it is not a language model.
    /// </summary>
    public sealed class FakeChatModel : IChatModel
    {
        public bool IsConfigured => true;

        public Task<ChatModelReply> NextAsync(string system, IReadOnlyList<ChatTurn> turns, IReadOnlyList<ChatToolDef> tools, CancellationToken ct)
        {
            var last = turns[^1];
            if (last.Results is { Count: > 0 }) return Task.FromResult(Text(Summarise(last.Results)));

            var said = (last.Text ?? "").Trim();
            var lower = said.ToLowerInvariant();

            ChatToolDef? Find(Func<ChatToolDef, bool> where) => tools.FirstOrDefault(where);
            bool Reads(ChatToolDef t) => !t.Name.EndsWith("_save") && !t.Name.Contains("_update") && !t.Name.Contains("_delete") && t.Name != "lookup_options"
                && !(t.InputSchema["required"] is JsonArray r && r.Count > 0);
            ChatToolDef? ReadWith(params string[] words) => Find(t => Reads(t) && words.Any(w => t.Name.Contains(w) || t.Description.ToLowerInvariant().Contains(w)));

            if (Regex.IsMatch(lower, @"\b(add|new|create)\b.*\bapartment\b") && Find(t => t.Name.EndsWith("_save") && t.Name.Contains("apartment")) is { } save)
            {
                var m = Regex.Match(said, @"(?:called|named)\s+(?<n>.+?)(?:\s+in\s+(?<c>[A-Za-z ]+?))?\s*$", RegexOptions.IgnoreCase);
                if (!m.Success) return Task.FromResult(Text("Sure. What is the apartment called, and which city is it in?"));
                var args = new JsonObject { ["ApartmentName"] = m.Groups["n"].Value.Trim() };
                if (m.Groups["c"].Success) args["City"] = m.Groups["c"].Value.Trim();
                return Task.FromResult(Call(save.Name, args));
            }
            var read =
                lower.Contains("forecast") ? ReadWith("forecast")
                : lower.Contains("upcoming") || lower.Contains("booking") ? ReadWith("booking")
                : lower.Contains("availab") || lower.Contains("enable") ? ReadWith("availab")
                : lower.Contains("promot") || lower.Contains("campaign") || lower.Contains("household") ? ReadWith("promot", "apartments")
                : lower.Contains("task") ? ReadWith("task")
                : lower.Contains("apartment") ? ReadWith("apartment")
                : null;
            if (read is not null) return Task.FromResult(Call(read.Name, new JsonObject()));

            var names = tools.Where(t => t.Name != "lookup_options").Select(t => t.Name.Replace('_', ' ')).Take(6);
            return Task.FromResult(Text("I can help with things like: " + string.Join(", ", names) + ". What would you like to do?"));
        }

        private static ChatModelReply Text(string text) => new(text, [], 120, 40);
        private static ChatModelReply Call(string tool, JsonObject args) => new("", [new ChatToolCall("call_" + Guid.NewGuid().ToString("N")[..8], tool, args)], 150, 30);

        private static string Summarise(IReadOnlyList<ChatToolResult> results)
        {
            var sb = new StringBuilder();
            foreach (var r in results)
            {
                var raw = r.Text.Replace("<data>", "").Replace("</data>", "").Trim();
                JsonNode? node = null;
                try { node = JsonNode.Parse(raw); } catch (System.Text.Json.JsonException) { }
                if (node is JsonObject o && o["status"]?.ToString() == "preview_shown_to_user") { sb.Append("I've prepared this for you. Please check it and press Confirm to save."); continue; }
                if (node is JsonObject n && n["status"]?.ToString() == "needs_changes")
                {
                    var missing = (n["problems"] as JsonObject)?.Select(kv => kv.Key) ?? [];
                    sb.Append("I still need: " + string.Join(", ", missing) + "."); continue;
                }
                if (r.IsError) { sb.Append("I couldn't do that: " + ((node as JsonObject)?["message"]?.ToString() ?? "it was refused") + "."); continue; }
                var items = node as JsonArray ?? (node as JsonObject)?.Select(kv => kv.Value).OfType<JsonArray>().FirstOrDefault();
                if (items is { Count: > 0 })
                {
                    sb.AppendLine($"I found {items.Count}:");
                    foreach (var it in items.Take(5).OfType<JsonObject>())
                        sb.AppendLine("• " + (new[] { "title", "name", "apartmentName", "brandName", "eventName", "date" }.Select(k => it.FirstOrDefault(kv => string.Equals(kv.Key, k, StringComparison.OrdinalIgnoreCase)).Value?.ToString()).FirstOrDefault(v => !string.IsNullOrWhiteSpace(v)) ?? "item"));
                }
                else if (node is JsonObject single) sb.Append(string.Join(", ", single.Take(4).Select(kv => $"{kv.Key}: {kv.Value}")));
                else sb.Append("Nothing found.");
            }
            return sb.ToString().Trim();
        }
    }
}
