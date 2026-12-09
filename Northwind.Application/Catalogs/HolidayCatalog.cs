namespace Northwind.Application.Catalogs;

public class HolidaySetting
{
    public string Name { get; set; } = "";
    public DateOnly Date { get; set; }
    public string Country { get; set; } = "";

}

public class HolidayCatalog
{
    private readonly Dictionary<(DateOnly Date, string Country), Holiday> _byDateAndCountry;

    public HolidayCatalog(List<HolidaySetting> holidays)
    {
        if(holidays is null || holidays.Count == 0){
            throw new ArgumentException("Holiday settings must contain at least one holiday.", nameof(holidays));
        }

        _byDateAndCountry = new Dictionary<(DateOnly, string), Holiday>(holidays.Count);

        foreach(var holiday in holidays)
        {
            var h = new Holiday(holiday.Date, holiday.Name, holiday.Country);
            Holiday? existing = FindOverlap(h);
            if (existing is not null)
                throw new ArgumentException(
                    $"Holiday '{h.Name}' ({h.Country}) on {h.Date} overlaps '{existing.Name}' ({existing.Country}) on the same date. " +
                    "A 'Both' holiday already covers US and CA.",
                    nameof(holidays));
            if(!_byDateAndCountry.TryAdd((h.Date, h.Country), h))
                throw new ArgumentException($"Duplicate holiday '{h.Name}' on {h.Date} for country '{h.Country}' found in settings.", nameof(holidays));
        }
    }

    // "Both" covers US and CA, so a "Both" holiday and a US or CA holiday on the same
    // date describe the same day off twice. They have different keys, so TryAdd alone
    // wouldn't catch it. Returns the holiday already loaded that overlaps, or null.
    private Holiday? FindOverlap(Holiday h)
    {
        string[] overlapping = h.Country == "Both" ? ["US", "CA"] : ["Both"];

        foreach (var country in overlapping)
        {
            if (_byDateAndCountry.TryGetValue((h.Date, country), out var existing))
                return existing;
        }
        return null;
    }

    public bool Exists(DateOnly date, string country){
        if(_byDateAndCountry.ContainsKey((date, country)) || _byDateAndCountry.ContainsKey((date, "Both"))){
            return true;
        }
        return false;
    }

    public bool Exists(DateOnly startDate, DateOnly endDate, string country)
    {
        if(_byDateAndCountry.Keys.Any(h => h.Date >= startDate && h.Date <= endDate && h.Country == country) || _byDateAndCountry.Keys.Any(h => h.Date >= startDate && h.Date <= endDate && h.Country == "Both"))
        {
            return true;
        }
        return false;
    }
    public void PrintHolidays()
    {
        foreach(var holiday in _byDateAndCountry.Values)
        {
            Console.WriteLine($"Holiday: {holiday.Name}, Date: {holiday.Date}, Country: {holiday.Country}");
        }
    }
}