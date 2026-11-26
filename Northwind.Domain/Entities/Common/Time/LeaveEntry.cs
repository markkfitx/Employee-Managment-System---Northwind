using Northwind.Domain.Types;

public sealed record LeaveEntry
{
    public EmployeeNumber EmployeeNumber { get; init; }
    public DateTime StartDate { get; init; }
    public DateTime EndDate { get; init; }
    public string Reason { get; init; }
    public LeaveType Type { get; init; }
    public bool? HalfDateStart { get; init; }
    public bool? HalfDateEnd { get; init; }
    public Status LeaveStatus { get; private set; } = Status.Pending;
    public EmployeeNumber? ApprovedById { get; private set; }
    public string? DeclineReason { get; private set; }
    public LeaveEntry(
        EmployeeNumber employeeNumber, 
        DateTime startDate, 
        DateTime endDate, 
        LeaveType type, 
        string? reason, 
        bool? halfDateStart, 
        bool? halfDateEnd
        )
    {
        EmployeeNumber = employeeNumber;
        StartDate = startDate;
        EndDate = endDate;
        Type = type;
        HalfDateStart = halfDateStart ?? false;
        HalfDateEnd = halfDateEnd ?? false;
        Reason = reason ?? "Reason not provided.";
    }

    public void ApproveLeave(EmployeeNumber approverId)
    {
        LeaveStatus = Status.Approved;
        ApprovedById = approverId;
    }

    public void DeclineLeave(EmployeeNumber approverId, string declineReason)
    {
        LeaveStatus = Status.Declined;
        ApprovedById = approverId;
        DeclineReason = declineReason ?? throw new ArgumentNullException(nameof(declineReason), "Decline reason cannot be null.");
    }

}