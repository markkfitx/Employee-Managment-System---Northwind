using System.Text.RegularExpressions;
namespace Northwind.Domain.Types;

public sealed record Address{
    private static readonly Regex UsZip = new(@"^[0-9]{5}(?:-[0-9]{4})?$", RegexOptions.Compiled);
    private static readonly Regex CaPostal = new(@"^[A-Z]\d[A-Z] ?\d[A-Z]\d$", RegexOptions.Compiled);
    private static readonly Regex RegionCode = new(@"^[A-Z]{2}$", RegexOptions.Compiled);

    public string Line1 {get;}
    public string? Line2 {get;}
    public string City {get;}
    public string Region { get; }      // State or province code: "ON", "TX"
    public string PostalCode { get; }
    public string Country { get; }     // "US" or "CA"

    public Address(string line1, string? line2, string city, string region, string postalCode, string country){
        Line1 = Required(line1, nameof(line1),200);
        Line2 = string.IsNullOrWhiteSpace(line2) ? null : Required(line2, nameof(line2), 200);
        City = Required(city, nameof(city), 200);

        Region = Required(region, nameof(region), 2).ToUpperInvariant();
        if (!RegionCode.IsMatch(Region))
            throw new ArgumentException("Region must be a 2-letter state of providence code.", nameof(region));

        Country = Required(country, nameof(country), 200);
        if (Country is not ("US" or "CA"))
            throw new ArgumentException("Country must be US or CA.", nameof(country));
        PostalCode = NormalizePostalCode(Required(postalCode, nameof(postalCode), 10), Country);
    }

    private static string NormalizePostalCode(string postalCode, string country){
        if(string.IsNullOrWhiteSpace(postalCode))
            throw new ArgumentException("A postal code is required but has been left empty", nameof(postalCode));

        if(string.IsNullOrWhiteSpace(country))
            throw new ArgumentException("Country code is required to properly set a postal code.", nameof(country));

        var code = country.ToUpperInvariant();
        if(code == "US"){
            if(!UsZip.IsMatch(postalCode))
                throw new ArgumentException("US ZIP code must be 12345 or 12345-6789.", "postalCode");
            return postalCode;
        }else{
            if (!CaPostal.IsMatch(postalCode.ToUpperInvariant()))
                throw new ArgumentException("Canadian postal code must look like A1A 1A1.", "postalCode");

            // Store one consistent form so "m5h1a1" and "M5H 1A1" end up equal.
            var compact = postalCode.Trim().ToUpperInvariant().Replace(" ", "");
            return $"{compact[..3]} {compact[3..]}";
        }

    }

    private static string Required(string value, string paramName, int maxLength){
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException($"{paramName} is required.", paramName);

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
            throw new ArgumentException($"{paramName} cannot be longer than {maxLength} characters.", paramName);

        return trimmed;
    }

    public override string ToString() =>
        Line2 is null
        ? $"{Line1}, {City}, {Region} {PostalCode}, {Country}"
        : $"{Line1}, {Line2}, {City}, {Region} {PostalCode}, {Country}";
}