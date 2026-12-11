namespace Northwind.Domain.Types;

// A North American (US or Canada) phone number, stored in E.164 form: "+15195550142".
//
// Accepts the usual ways people type a number and keeps only the digits, so
// "(519) 555-0142", "519.555.0142", "1-519-555-0142" and "+1 519 555 0142" all
// become "+15195550142" and compare equal.
//
// Always holds a valid number. A missing phone is represented by not having a
// PhoneNumber at all (Person.Phone is PhoneNumber?), not by an empty one.
public sealed record PhoneNumber
{
    public const string CountryCode = "1";

    public string Phone { get; }

    public PhoneNumber(string phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
            throw new ArgumentException("Phone number is required.", nameof(phone));

        Phone = ToE164(phone);
    }

    private static string ToE164(string phone)
    {
        // Letters or other symbols mean it isn't a phone number, e.g. "call me" or "519-555-01x2".
        if (phone.Any(c => !char.IsDigit(c) && c is not (' ' or '-' or '.' or '(' or ')' or '+')))
            throw new ArgumentException($"'{phone}' contains characters that aren't allowed in a phone number.", nameof(phone));

        var digits = string.Concat(phone.Where(char.IsDigit));

        // Drop the country code if it was included: "15195550142" -> "5195550142".
        if (digits.Length == 11 && digits.StartsWith(CountryCode))
            digits = digits[1..];

        if (digits.Length != 10)
            throw new ArgumentException(
                $"'{phone}' must have 10 digits, optionally starting with +1 (e.g. +15195550142).", nameof(phone));

        // North American numbering: the area code and the exchange (the next 3 digits)
        // can't start with 0 or 1.
        if (digits[0] is '0' or '1')
            throw new ArgumentException($"'{phone}' has an invalid area code ({digits[..3]}).", nameof(phone));
        if (digits[3] is '0' or '1')
            throw new ArgumentException($"'{phone}' has an invalid exchange ({digits[3..6]}).", nameof(phone));

        return $"+{CountryCode}{digits}";
    }

    public override string ToString() => Phone;
}
