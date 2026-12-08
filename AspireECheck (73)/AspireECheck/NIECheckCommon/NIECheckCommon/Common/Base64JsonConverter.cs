using System;
using System.Text.Json;
using System.Text.Json.Serialization;
namespace NIECheckCommon.Common
{
    public class Base64JsonConverterJson<T> : JsonConverter<T>
    {
        public override T? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            var base64 = reader.GetString();
            if (string.IsNullOrEmpty(base64))
                return default;

            var json = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(base64));
            return JsonSerializer.Deserialize<T>(json, options);
        }

        public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options)
        {
            var json = JsonSerializer.Serialize(value, options);
            var base64 = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(json));
            writer.WriteStringValue(base64);
        }
    }
}