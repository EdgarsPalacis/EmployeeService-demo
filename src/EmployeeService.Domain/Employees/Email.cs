namespace EmployeeService.Domain.Employees;

public sealed record Email
{
    public const int MaxLength = 254;

    public Email(string email)
    {
        ArgumentNullException.ThrowIfNull(email);
        var normalizedEmail = email.Trim().ToLowerInvariant();
        if (!IsValid(normalizedEmail)) throw new ArgumentException($"'{email}' is not a valid email address.", nameof(email));
        Value = normalizedEmail;
    }

    public string Value { get; }

    public override string ToString() => Value;

    private static bool IsValid(string value)
    {
        if (value.Length is 0 or > MaxLength || value.Contains(' ')) return false;

        var at = value.IndexOf('@');
        return at > 0 && at == value.LastIndexOf('@') && at < value.Length - 1;
    }
}