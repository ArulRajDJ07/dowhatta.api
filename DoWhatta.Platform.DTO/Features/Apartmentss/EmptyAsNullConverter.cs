using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DoWhatta.Platform.DTO.Features.Apartmentss
{
    /// <summary>
    /// Reads an optional number the app may send as null, as "" or as text ("1500"), so a cleared field is an empty
    /// value and not a 400. Anything that is not a number still fails.
    /// </summary>
    public sealed class EmptyAsNullConverter<T> : JsonConverter<T?> where T : struct, IParsable<T>
    {
        public override T? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            switch (reader.TokenType)
            {
                case JsonTokenType.Null:
                    return null;
                case JsonTokenType.String:
                    var text = reader.GetString();
                    if (string.IsNullOrWhiteSpace(text)) return null;
                    if (T.TryParse(text.Trim(), CultureInfo.InvariantCulture, out var parsed)) return parsed;
                    throw new JsonException($"'{text}' is not a number.");
                case JsonTokenType.Number:
                    return JsonSerializer.Deserialize<T>(ref reader, options);
                default:
                    throw new JsonException("Expected a number.");
            }
        }

        public override void Write(Utf8JsonWriter writer, T? value, JsonSerializerOptions options)
        {
            if (value is null) writer.WriteNullValue();
            else JsonSerializer.Serialize(writer, value.Value, options);
        }
    }
}
