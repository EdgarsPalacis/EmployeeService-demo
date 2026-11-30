using System.Text.Json.Serialization;

namespace EmployeeService.Api.Common;

/// <summary>
/// Base of everything the API returns under its own URL.
/// It carries the links, so each resource declares only its data.
/// </summary>
public abstract record Resource
{
    /// <summary>
    /// The operations available on this resource in its current state, keyed by operation name.
    /// Left out of the JSON while it is not set.
    /// </summary>
    [JsonPropertyName("_links")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyDictionary<string, Link>? Links { get; init; }
}
