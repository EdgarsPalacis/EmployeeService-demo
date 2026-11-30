using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EmployeeService.Api.Common;

internal sealed class TimeOnlyJsonConverter : JsonConverter<TimeOnly>
{
    private const string WriteFormat = "HH:mm";
    private static readonly string[] ReadFormats = ["HH:mm", "HH:mm:ss"];

    public override TimeOnly Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.String &&
            TimeOnly.TryParseExact(reader.GetString(), ReadFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
        {
            return time;
        }

        throw new JsonException("A time must be written as hours and minutes, for example \"09:30\".");
    }

    public override void Write(Utf8JsonWriter writer, TimeOnly value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.ToString(WriteFormat, CultureInfo.InvariantCulture));
}
