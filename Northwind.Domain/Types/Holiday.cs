public sealed record Holiday
{
    public DateOnly Date { get; }
    public string Name { get; }
    public string Country { get; }
    public Holiday(DateOnly date, string name, string country)
    {
        Date = date == default ? throw new ArgumentException("Holiday date must be valid.", nameof(date)) : date;
        Name = string.IsNullOrWhiteSpace(name) ? throw new ArgumentException("Holiday name is required.", nameof(name)) : name.Trim();
        Country = country == null ? throw new ArgumentException("Holiday country cannot be null.", nameof(country)) : ValidateCountry(country);
    }

    private static string ValidateCountry(string country)
    {
        if(country is not ("US" or "CA" or "Both"))
            throw new ArgumentException("Holiday country must be 'US', 'CA', or 'Both'.", nameof(country));
        return country;
    }
}