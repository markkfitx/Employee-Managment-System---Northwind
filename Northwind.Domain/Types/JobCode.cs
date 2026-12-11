// A job the company defines once (e.g. "Software Engineer I"), loaded from
// appsettings.json into JobCodeCatalog. Employees store only the Code.
//
// A job code isn't owned by one department; AllowedDepartments lists the
// departments it can be used in.
public sealed record JobCode
{
    public string Code { get; }
    public string Description { get; }
    public int HeadCount { get; }   // budgeted number of employees in this job code
    public int FilledCount { get; }  // number of employees currently in this job code, updated by EmployeeService
    public int JobLevel {get;} // Job level, used for sorting job codes in the UI. Lower numbers are more junior.
    public bool IsManagerial {get;} // True if this job code is considered a management position, used for sorting job codes in the UI.

    // One salary band per currency, keyed by currency code ("USD", "CAD").
    // Each country sets its own range from its own job market, so the CAD band is
    // not a converted USD band. An employee's band is picked by the currency they're
    // paid in (which follows their work location, BR-24): use BandFor(currency).
    // A job with no band for a currency can't be filled in that country.
    public IReadOnlyDictionary<string, SalaryBand> SalaryBands { get; }

    // Case-insensitive, so "eng" and "ENG" match. Read-only so it can't be changed after loading.
    public IReadOnlySet<string> AllowedDepartments { get; }

    public JobCode(string code, string description, IEnumerable<string> allowedDepartments, IEnumerable<SalaryBand> salaryBands, int headCount = 1, int jobLevel = 1, bool isManagerial = false)
    {
        code = ValidateCode(code);
        if (string.IsNullOrWhiteSpace(description))
            throw new ArgumentException($"Job code '{code}' must have a description.", nameof(description));

        ArgumentNullException.ThrowIfNull(allowedDepartments);
        var departments = new HashSet<string>(
            allowedDepartments.Select(d => d.Trim().ToUpperInvariant()),
            StringComparer.OrdinalIgnoreCase);
        if (departments.Count == 0)
            throw new ArgumentException($"Job code '{code}' must have at least one allowed department.", nameof(allowedDepartments));

        ArgumentNullException.ThrowIfNull(salaryBands);
        var bands = new Dictionary<string, SalaryBand>(StringComparer.OrdinalIgnoreCase);
        foreach (var band in salaryBands)
        {
            if (band is null)
                throw new ArgumentException($"Job code '{code}' has an empty salary band.", nameof(salaryBands));
            if (!bands.TryAdd(band.Currency, band))
                throw new ArgumentException($"Job code '{code}' has more than one {band.Currency} salary band.", nameof(salaryBands));
        }
        if (bands.Count == 0)
            throw new ArgumentException($"Job code '{code}' must have at least one salary band.", nameof(salaryBands));

        Code = code;
        Description = description;
        HeadCount = ValidateHeadCount(headCount);
        JobLevel = ValidateJobLevel(jobLevel);
        SalaryBands = bands.AsReadOnly();
        IsManagerial = isManagerial;
        AllowedDepartments = departments;
    }

    // The salary band for employees paid in this currency.
    public SalaryBand BandFor(string currency)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(currency);
        return SalaryBands.TryGetValue(currency.Trim(), out var band)
            ? band
            : throw new InvalidOperationException(
                $"Job code '{Code}' has no {currency.Trim().ToUpperInvariant()} salary band, so it can't be filled by an employee paid in {currency.Trim().ToUpperInvariant()}. " +
                $"Bands: {string.Join(", ", SalaryBands.Keys)}.");
    }

    private string ValidateCode(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Job code cannot be null or whitespace.", nameof(code));
        if (code.Length < 3)
            throw new ArgumentException($"Job code '{code}' must be at least 3 characters long.", nameof(code));
        if (!code.All(c => char.IsUpper(c) || char.IsDigit(c)))
            throw new ArgumentException($"Job code '{code}' must contain only uppercase letters and digits.", nameof(code));
        return code;
    }

    private int ValidateHeadCount(int headCount)
    {
        if (headCount < 0)
            throw new ArgumentException("Head count cannot be negative.", nameof(headCount));
        if (headCount < 1)
            throw new ArgumentException("Head count must be at least 1.", nameof(headCount));
        return headCount;
    }

    public bool IsAllowedIn(string departmentCode) => AllowedDepartments.Contains(departmentCode);
    private int ValidateJobLevel(int jobLevel)
    {
        if (jobLevel < 1)
            throw new ArgumentException("Job level must be at least 1.", nameof(jobLevel));
        if (jobLevel > 8)
            throw new ArgumentException("Job level cannot exceed 8.", nameof(jobLevel));
        return jobLevel;
    }
}
