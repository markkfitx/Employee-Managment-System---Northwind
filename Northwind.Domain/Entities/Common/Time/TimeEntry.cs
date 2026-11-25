using Northwind.Domain.Types;

public sealed record TimeEntry{
    public enum Status{
        Open,
        Pending,
        Canceled,
        Approved,
        Declined,
        Draft
    }

    public EmployeeNumber EmpNo {get; private set;}
    public DateOnly WorkDate {get; private set;}
    public double Hours {get; private set;}
    public Status Entrystatus {get; private set;}
    public EmployeeNumber? ApprovedById {get; private set;}
    public string Notes {get; private set;}

    public TimeEntry(
        EmployeeNumber empNo, 
        DateOnly workDate, 
        double hours, 
        Status entryStatus,
        EmployeeNumber? approvedById,
        string? notes
        ){
            EmpNo = empNo;
            WorkDate = workDate;
            Hours = hours;
            Entrystatus = entryStatus;
            ApprovedById = approvedById;
            Notes = notes == "" ? null : notes;
        }
}