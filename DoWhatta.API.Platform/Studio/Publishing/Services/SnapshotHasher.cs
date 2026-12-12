using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using DoWhatta.API.Studio.Publishing.Models;

namespace DoWhatta.API.Studio.Publishing.Services
{
    /// <summary>
    /// Serializes publish payloads and hashes them. The hash covers the stored JSON with its "manifest" property
    /// removed, re-written through <see cref="JsonNode"/>, so it can be checked later from the stored text alone,
    /// even after the entity classes gain properties.
    /// </summary>
    public static class SnapshotHasher
    {
        public static readonly JsonSerializerOptions PayloadOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false
        };

        public const string ManifestProperty = "manifest";

        public static string Serialize(ApplicationContextSnapshotPayload payload) =>
            JsonSerializer.Serialize(payload, PayloadOptions);

        /// <summary>Hash of a stored payload, ignoring its manifest. Null when the text is not a JSON object.</summary>
        public static string? ComputeHash(string payloadJson)
        {
            JsonNode? node;
            try { node = JsonNode.Parse(payloadJson); }
            catch (JsonException) { return null; }
            if (node is not JsonObject obj) return null;

            obj.Remove(ManifestProperty);
            var canonical = obj.ToJsonString(PayloadOptions);
            return "sha256:" + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)));
        }

        /// <summary>The manifest stored in a payload, or null when it has none.</summary>
        public static SnapshotManifest? ReadManifest(string payloadJson)
        {
            try
            {
                using var doc = JsonDocument.Parse(payloadJson);
                return doc.RootElement.ValueKind == JsonValueKind.Object
                       && doc.RootElement.TryGetProperty(ManifestProperty, out var m)
                       && m.ValueKind == JsonValueKind.Object
                    ? m.Deserialize<SnapshotManifest>(PayloadOptions)
                    : null;
            }
            catch (JsonException)
            {
                return null;
            }
        }
    }
}
