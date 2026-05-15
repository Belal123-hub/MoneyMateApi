using System.Text.Json;
using System.Text.Json.Serialization;

namespace DTO.Converters
{
    public class DictionaryStringDecimalConverter : JsonConverter<Dictionary<string, decimal>>
    {
        public override Dictionary<string, decimal> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            // Be tolerant to bad payloads from old clients/servers:
            // [] is treated as empty object.
            if (reader.TokenType == JsonTokenType.StartArray)
            {
                while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
                {
                }
                return new Dictionary<string, decimal>();
            }

            if (reader.TokenType != JsonTokenType.StartObject)
                throw new JsonException("Expected object for dictionary value.");

            var result = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);

            while (reader.Read())
            {
                if (reader.TokenType == JsonTokenType.EndObject)
                    return result;

                if (reader.TokenType != JsonTokenType.PropertyName)
                    throw new JsonException("Expected property name.");

                var key = reader.GetString() ?? string.Empty;

                if (!reader.Read())
                    throw new JsonException("Unexpected end while reading dictionary value.");

                decimal value;
                if (reader.TokenType == JsonTokenType.Number && reader.TryGetDecimal(out var decimalValue))
                {
                    value = decimalValue;
                }
                else if (reader.TokenType == JsonTokenType.String &&
                         decimal.TryParse(reader.GetString(), out var parsed))
                {
                    value = parsed;
                }
                else
                {
                    throw new JsonException("Dictionary value must be a decimal.");
                }

                result[key] = value;
            }

            throw new JsonException("Unexpected end of JSON.");
        }

        public override void Write(Utf8JsonWriter writer, Dictionary<string, decimal> value, JsonSerializerOptions options)
        {
            // Always emit object shape {} for empty dictionary.
            writer.WriteStartObject();
            foreach (var item in value)
            {
                writer.WriteNumber(item.Key, item.Value);
            }
            writer.WriteEndObject();
        }
    }
}
