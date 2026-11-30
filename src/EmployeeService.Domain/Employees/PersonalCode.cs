namespace EmployeeService.Domain.Employees;

public sealed record PersonalCode
{
    public const int MaxLength = 12;

    private const int DigitCount = 11;
    private const int HyphenPosition = 6;

    public PersonalCode(string personalCode)
    {
        ArgumentNullException.ThrowIfNull(personalCode);

        if (!TryNormalize(personalCode.Trim(), out var normalized))
            throw new ArgumentException("A personal code must be 11 digits, with an optional hyphen after the sixth digit.", nameof(personalCode));

        Value = normalized;
    }

    public string Value { get; }

    public override string ToString() => Value;

    private static bool TryNormalize(string value, out string normalized)
    {
        normalized = string.Empty;

        var digits = value.Length == MaxLength && value[HyphenPosition] == '-'
            ? value.Remove(HyphenPosition, 1)
            : value;

        if (digits.Length != DigitCount || !digits.All(char.IsAsciiDigit)) return false;

        normalized = $"{digits[..HyphenPosition]}-{digits[HyphenPosition..]}";
        return true;
    }
}
