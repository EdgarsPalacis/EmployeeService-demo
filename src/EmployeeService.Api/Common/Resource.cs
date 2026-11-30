using System.Text.Json.Serialization;

namespace EmployeeService.Api.Common;

public abstract record Resource
{
    [JsonPropertyName("_links")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyDictionary<string, Link>? Links { get; init; }
}
