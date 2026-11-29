public sealed record Department
{
    public string Code { get; }
    public string Name { get; }
    public string? Description { get; }
    public IReadOnlyCollection<string> AllowedCodes { get; }
    public Department(string code, string name, string? description = null, IReadOnlyCollection<string>? allowedCodes = null)
    {
        Code = VerifyDepartmentCode(code);
        Name = name;
        Description = description;
        AllowedCodes = allowedCodes ?? Array.Empty<string>();
    }

    public static string VerifyDepartmentCode(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Department code cannot be null or whitespace.", nameof(code));
        if (code.Length < 2)
            throw new ArgumentException("Department code must be at least 2 characters long.", nameof(code));
        if (!code.All(char.IsUpper))
            throw new ArgumentException("Department code must be in uppercase.", nameof(code));
        return code;
    }


}