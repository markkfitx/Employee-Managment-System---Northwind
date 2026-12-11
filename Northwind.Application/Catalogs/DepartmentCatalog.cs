
namespace Northwind.Application.Catalogs;

public sealed class DepartmentSetting
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string? ParentDepartment { get; set; }
    public string CostCenter { get; set; } = "";
    public bool IsActive { get; set; } = true;   // departments in the settings are active unless marked otherwise
}
public sealed class DepartmentCatalog
{
    private readonly Dictionary<string, Department> _byCode;

    public DepartmentCatalog(List<DepartmentSetting> settings)
    {
        if(settings is null || settings.Count == 0)
            throw new ArgumentException("Department settings must contain at least one department.", nameof(settings));
        
        _byCode = new Dictionary<string, Department>(settings.Count, StringComparer.OrdinalIgnoreCase);

        foreach(var setting in settings)
        {
            if(string.IsNullOrWhiteSpace(setting.Code))
                throw new ArgumentException("Department code cannot be null or whitespace.", nameof(setting.Code));
            if(string.IsNullOrWhiteSpace(setting.Name))
                throw new ArgumentException("Department name cannot be null or whitespace.", nameof(setting.Name));
            // No head is set from settings: department heads are employees, who don't exist yet at startup.
            var department = new Department(setting.Code, setting.Name, setting.IsActive, setting.CostCenter, headEmployeeId: null, setting.ParentDepartment);
            if(!_byCode.TryAdd(department.Code, department))
                throw new ArgumentException($"Duplicate department code '{department.Code}' found in settings.", nameof(setting.Code));
        }

        // Second pass, once every department is loaded, so a parent listed later in the
        // file is still found. Only checks the parent exists; tree rules (no loops,
        // max 4 levels) are BR-15 in section 3.
        foreach (var department in _byCode.Values)
        {
            if (department.ParentDepartmentCode is not null && !_byCode.ContainsKey(department.ParentDepartmentCode))
                throw new ArgumentException(
                    $"Department '{department.Code}' has unknown parent department '{department.ParentDepartmentCode}'. " +
                    $"Valid codes: {string.Join(", ", _byCode.Keys)}.",
                    nameof(settings));
        }

    }

    public bool Exists(string code) => _byCode.ContainsKey(code);
    public Department Get(string code) =>
        _byCode.TryGetValue(code, out var department)
            ? department
            : throw new ArgumentException(
                $"Department '{code}' not found. Valid codes: {string.Join(", ", _byCode.Keys)}.", nameof(code));
    public IReadOnlyCollection<Department> All => _byCode.Values;
}