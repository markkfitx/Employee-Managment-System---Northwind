using Northwind.Domain;

public sealed class LeaveRequest : Entity 
{
    public EmployeeNumber EmployeeNumber { get; }
    public DateRange Dates { get; }
    public string? Reason { get; }
    public LeaveType Type { get; }
    public bool HalfDayStart { get; }
    public bool HalfDayEnd { get; }
    public LeaveStatus LeaveStatus { get; private set; } = LeaveStatus.Draft;
    public EmployeeNumber? ApproverId { get; private set; }
    public string? DecisionNote { get; private set; }
    public LeaveRequest(
        EmployeeNumber employeeNumber, 
        DateRange dates, 
        LeaveType type,  
        bool halfDayStart = false,
        bool halfDayEnd = false,
        string? reason = null
        )
    {
        ArgumentNullException.ThrowIfNull(employeeNumber);
        ArgumentNullException.ThrowIfNull(dates);
        if (!Enum.IsDefined(type))
            throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown leave type.");

        EmployeeNumber = employeeNumber;
        Dates = dates;
        Type = type;
        HalfDayStart = halfDayStart;
        HalfDayEnd = halfDayEnd;
        Reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();   // a blank reason means no reason
    }
    public void Submit() => LeaveStatus = LeaveStatus.Submitted;
    public void ApproveLeave(EmployeeNumber approverId)
    {
        LeaveStatus = LeaveStatus.Approved;
        ApproverId = approverId;
    }

    public void DeclineLeave(EmployeeNumber approverId, string declineReason)
    {
        LeaveStatus = LeaveStatus.Rejected;
        ApproverId = approverId;
        DecisionNote = declineReason ?? throw new ArgumentNullException(nameof(declineReason), "Decline reason cannot be null.");
    }

}