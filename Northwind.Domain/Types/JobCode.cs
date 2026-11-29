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

    // Case-insensitive, so "eng" and "ENG" match. Read-only so it can't be changed after loading.
    public IReadOnlySet<string> AllowedDepartments { get; }

    public JobCode(string code, string description, IEnumerable<string> allowedDepartments, int headCount = 1)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Job code cannot be null or whitespace.", nameof(code));
        if (code.Length < 3)
            throw new ArgumentException($"Job code '{code}' must be at least 3 characters long.", nameof(code));
        if (!code.All(c => char.IsUpper(c) || char.IsDigit(c)))
            throw new ArgumentException($"Job code '{code}' must contain only uppercase letters and digits.", nameof(code));
        if (string.IsNullOrWhiteSpace(description))
            throw new ArgumentException($"Job code '{code}' must have a description.", nameof(description));
        if (headCount < 0)
            throw new ArgumentException($"Job code '{code}' cannot have a negative head count.", nameof(headCount));

        ArgumentNullException.ThrowIfNull(allowedDepartments);
        var departments = new HashSet<string>(
            allowedDepartments.Select(d => d.Trim().ToUpperInvariant()),
            StringComparer.OrdinalIgnoreCase);
        if (departments.Count == 0)
            throw new ArgumentException($"Job code '{code}' must have at least one allowed department.", nameof(allowedDepartments));

        Code = code;
        Description = description;
        HeadCount = headCount;
        AllowedDepartments = departments;
    }

    public bool IsAllowedIn(string departmentCode) => AllowedDepartments.Contains(departmentCode);
}
