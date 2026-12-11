namespace Northwind.Application.Catalogs;

// One salary band inside a job code's "SalaryBands" list in appsettings.json:
//   { "Currency": "USD", "Min": 50000, "Max": 100000 }
public sealed class SalaryBandSetting
{
    public string Currency { get; set; } = "";
    public decimal Min { get; set; }
    public decimal Max { get; set; }
}

// One entry in "JobCodes" in appsettings.json.
public sealed class JobCodeSetting
{
    public string Code { get; set; } = "";
    public List<SalaryBandSetting> SalaryBands { get; set; } = new List<SalaryBandSetting>();
    public int HeadCount { get; set; } = 0;
    public int JobLevel { get; set; } = 0;
    public bool IsManagerial { get; set; } = false;
    public string? Description { get; set; }
    public List<string> AllowedDepartments { get; set; } = new List<string>();
}

// All job codes defined in appsettings.json, looked up by code.
// Built after DepartmentCatalog so every allowed department can be checked.
public sealed class JobCodeCatalog
{
    private readonly Dictionary<string, JobCode> _byCode;

    public JobCodeCatalog(List<JobCodeSetting> settings, DepartmentCatalog departments)
    {
        if (settings is null || settings.Count == 0)
            throw new ArgumentException("Job code settings must contain at least one job code.", nameof(settings));

        _byCode = new Dictionary<string, JobCode>(settings.Count, StringComparer.OrdinalIgnoreCase);

        foreach (var setting in settings)
        {
            // Every allowed department must exist, not just one of them, so a typo can't slip through.
            var unknown = setting.AllowedDepartments.Where(d => !departments.Exists(d)).ToList();
            if (unknown.Count > 0)
                throw new ArgumentException(
                    $"Job code '{setting.Code}' lists unknown department(s): {string.Join(", ", unknown)}.",
                    nameof(setting.AllowedDepartments));

            // JobCode's constructor checks the code format, description and that the list isn't empty.
            // Money checks each currency is USD or CAD; SalaryBand checks Min > 0 and Max >= Min;
            // JobCode checks there's at least one band and no currency appears twice.
            var salaryBands = setting.SalaryBands.Select(b => new SalaryBand(
                new Money(b.Min, b.Currency),
                new Money(b.Max, b.Currency)));
            var jobCode = new JobCode(setting.Code, setting.Description!, setting.AllowedDepartments, salaryBands, setting.HeadCount, setting.JobLevel, setting.IsManagerial);
            if (!_byCode.TryAdd(jobCode.Code, jobCode))
                throw new ArgumentException($"Duplicate job code '{jobCode.Code}' found in settings.", nameof(setting.Code));
        }
    }

    public bool Exists(string code) => _byCode.ContainsKey(code);

    public JobCode Get(string code) =>
        _byCode.TryGetValue(code, out var jobCode)
            ? jobCode
            : throw new ArgumentException(
                $"Job code '{code}' not found. Valid codes: {string.Join(", ", _byCode.Keys)}.", nameof(code));

    public IReadOnlyCollection<JobCode> All => _byCode.Values;

    public IEnumerable<JobCode> ForDepartment(string departmentCode) =>
        _byCode.Values.Where(j => j.IsAllowedIn(departmentCode));
}
