// An employee's company ID, shown as "E000123".
//
// Immutable: Value is set once in the constructor and has no setter. Being a
// record, two EmployeeNumbers with the same Value are equal, so it works as a
// dictionary key and in comparisons.
//
// This type only guarantees the number is well-formed. Uniqueness is the job of
// whoever issues numbers (IEmployeeNumberGenerator), because only the issuer
// knows which numbers are already taken.
public sealed record EmployeeNumber
{
    public const string Prefix = "NW-";
    public const int Digits = 6;
    public const int MaxValue = 999_999;

    public string Value { get; }

    public EmployeeNumber(int value)
    {
        if (value is < 1 or > MaxValue)
            throw new ArgumentOutOfRangeException(nameof(value), value, $"Employee number must be between 1 and {MaxValue}.");
        Value = $"{Prefix}{value.ToString($"D{Digits}")}";
    }
    public static EmployeeNumber Parse(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            throw new ArgumentException("Employee number is required.", nameof(text));

        var digits = text.Trim();
        if (digits.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase))
            digits = digits[Prefix.Length..];

        if (!int.TryParse(digits, out var value))
            throw new FormatException($"'{text}' is not a valid employee number (expected e.g. {new EmployeeNumber(123)}).");
        return new EmployeeNumber(value);
    }

    public override string ToString() => Value;
}
