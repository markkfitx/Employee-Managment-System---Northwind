public sealed record Department
{
    public Guid Id { get; }
    public string Code { get; }
    public string Name { get; }
    public string? Description { get; }
    public IReadOnlyCollection<string> AllowedCodes { get; }
    public Department(string code, string name, IReadOnlyCollection<string> allowedCodes, string? description = null)
    {
        Id = Guid.NewGuid();
        Code = VerifyDepartmentCode(code, allowedCodes);
        Name = name;
        Description = description;
    }

    public static string VerifyDepartmentCode(string code, IReadOnlyCollection<string> allowedCodes)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Department code cannot be null or whitespace.", nameof(code));
        if (code.Length != 3)
            throw new ArgumentException("Department code must be exactly 3 characters long.", nameof(code));
        if (!code.All(char.IsUpper))
            throw new ArgumentException("Department code must be in uppercase.", nameof(code));
        if (!allowedCodes.Contains(code))
            throw new ArgumentException($"Department code '{code}' is not in the list of allowed codes.", nameof(code));
        return code;
    }
}