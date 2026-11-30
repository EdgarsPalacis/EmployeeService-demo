using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EmployeeService.Api.Common;

/// <summary>
/// Reads and writes times of day as hours and minutes, for example "09:30".
/// Time entries are whole minutes, so seconds would only be noise in the JSON.
/// A time with seconds, such as "09:30:00", is still accepted when read.
/// </summary>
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
