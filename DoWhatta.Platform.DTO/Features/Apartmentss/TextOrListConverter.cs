using System.Text.Json;
using System.Text.Json.Serialization;

namespace DoWhatta.Platform.DTO.Features.Apartmentss
{
    /// <summary>
    /// Reads a text property that holds a multi-choice answer. The runtime web posts a multi-choice field as a JSON list
    /// (["Banners","Flyers"]); older callers post one text. A list is stored as one comma-separated text, which is
    /// what the web reads back and splits again. An empty list is null. Anything else still fails.
    /// </summary>
    public sealed class TextOrListConverter : JsonConverter<string?>
    {
        public override string? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            switch (reader.TokenType)
            {
                case JsonTokenType.Null:
                    return null;
                case JsonTokenType.String:
                    return reader.GetString();
                case JsonTokenType.StartArray:
                    var items = new List<string>();
                    while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
                    {
                        if (reader.TokenType != JsonTokenType.String) throw new JsonException("Expected a list of text values.");
                        var item = reader.GetString()?.Trim();
                        if (!string.IsNullOrEmpty(item)) items.Add(item);
                    }
                    return items.Count == 0 ? null : string.Join(", ", items);
                default:
                    throw new JsonException("Expected text or a list of text values.");
            }
        }

        public override void Write(Utf8JsonWriter writer, string? value, JsonSerializerOptions options)
        {
            if (value is null) writer.WriteNullValue();
            else writer.WriteStringValue(value);
        }
    }
}
