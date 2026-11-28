public sealed record Building
{
    public Guid Id { get; }
    public string Name { get; }
    public string? Description { get; }
    public Department? Department { get; set; }  // optional association with a department
    public Building(string name, Department? department = null, string? description = null)
    {
        Id = Guid.NewGuid();
        Name = name;
        Description = description;
        Department = department;
    }
}