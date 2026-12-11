using Northwind.Domain;

// Hours one employee worked on one day (spec 2.2). Used by Hourly and Contract pay.
public sealed class TimeEntry : Entity
{
    public EmployeeNumber EmployeeNumber { get; }
    public DateOnly WorkDate { get; }
    public decimal Hours { get; }               // 0.25 to 16, in 0.25 steps
    public string? ProjectCode { get; }
    public string? Notes { get; }
    public TimeEntryStatus Status { get; private set; }
    public EmployeeNumber? ApprovedById { get; private set; }

    public TimeEntry(
        EmployeeNumber employeeNumber,
        DateOnly workDate,
        decimal hours,
        TimeEntryStatus status,
        EmployeeNumber? approvedById,
        string? notes,
        string? projectCode = null)
    {
        ArgumentNullException.ThrowIfNull(employeeNumber);
        if (workDate == default)
            throw new ArgumentException("Work date is required.", nameof(workDate));
        if (hours < 0.25m || hours > 16m || hours % 0.25m != 0)
            throw new ArgumentOutOfRangeException(nameof(hours), hours, "Hours must be 0.25–16 in 0.25 steps.");
        if (!Enum.IsDefined(status))
            throw new ArgumentOutOfRangeException(nameof(status), status, "Unknown time entry status.");

        EmployeeNumber = employeeNumber;
        WorkDate = workDate;
        Hours = hours;
        Status = status;
        ApprovedById = approvedById;
        Notes = BlankToNull(notes);
        ProjectCode = BlankToNull(projectCode);
    }

    // Optional text is stored as null when it's missing or blank, so "" and null mean the same thing.
    private static string? BlankToNull(string? text) =>
        string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
