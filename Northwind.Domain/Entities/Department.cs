using System.Text.RegularExpressions;
using Northwind.Domain;

public sealed class Department : Entity
{
    public string Code { get; }
    public string Name { get; }
    public string? ParentDepartmentCode { get; private set; }
    public bool IsActive { get; }
    public EmployeeNumber? HeadEmployeeId { get; }
    public string CostCenter { get; }
    public Department(string code, string name, bool isActive, string costCenter, EmployeeNumber? headEmployeeId, string? parentDepartmentCode)
    {
        Code = code is null ? throw new ArgumentNullException(nameof(code)) : VerifyDepartmentCode(code);
        Name = name is null ? throw new ArgumentNullException(nameof(name)) : ValidateName(name);
        ParentDepartmentCode = parentDepartmentCode is null ? null : VerifyDepartmentCode(parentDepartmentCode);
        IsActive = isActive;
        CostCenter = costCenter is null ? throw new ArgumentNullException(nameof(costCenter))
                   : string.IsNullOrWhiteSpace(costCenter) ? throw new ArgumentException("Cost center is required.", nameof(costCenter))
                   : ValidateCostCenter(costCenter);
        HeadEmployeeId = headEmployeeId;
    }
    private static string ValidateName(string name){
        name = name.Trim();
        if(string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Name cannot be empty.", nameof(name));
        if(name.Length > 100)
            throw new ArgumentException("Name too long.", nameof(name));
        return name;
    }
    public static string VerifyDepartmentCode(string code)
    {
        var stripped = code.Trim();
        if (string.IsNullOrWhiteSpace(stripped))
            throw new ArgumentException("Department code cannot be null or whitespace.", nameof(code));
        if (stripped.Length < 2)
            throw new ArgumentException("Department code must be at least 2 characters long.", nameof(code));
        if (stripped.Length > 6)
            throw new ArgumentException("Department code must be no more than 6 characters long.", nameof(code));
        if (!stripped.All(char.IsUpper))
            throw new ArgumentException("Department code must be in uppercase.", nameof(code));
        return stripped;
    }

    // Format "CC-" + 4 digits, e.g. "CC-1001" (spec 2.2). Cost centers are assigned by
    // Finance, not generated, and two departments may share one, so only the format is
    // checked here. Lowercase input ("cc-1001") is accepted and stored in uppercase.
    private static readonly Regex CostCenterFormat = new(@"^CC-[0-9]{4}$", RegexOptions.Compiled);

    private static string ValidateCostCenter(string costCenter){
        string trimmed = costCenter.Trim().ToUpperInvariant();
        if(!CostCenterFormat.IsMatch(trimmed))
            throw new ArgumentException(
                $"Cost center '{costCenter}' must be 'CC-' followed by 4 digits, e.g. CC-1001.", nameof(costCenter));

        return trimmed;
    }
}