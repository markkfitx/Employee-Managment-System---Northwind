
namespace Northwind.Application.Catalogs;

public sealed class DepartmentSetting
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Description { get; set; }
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

            var department = new Department(setting.Code, setting.Name, setting.Description);
            if(!_byCode.TryAdd(department.Code, department))
                throw new ArgumentException($"Duplicate department code '{department.Code}' found in settings.", nameof(setting.Code));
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