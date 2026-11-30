using Northwind.People;
using Northwind.Domain.Types;


public class Employee : Person{
    // Get-only (no setter at all), so it can only be set in the constructor and never changes.
    public EmployeeNumber EmpNo { get; }
    public Guid PositionId {get;  private set;}

    public EmployeeStatus Status {get; private set;}    
    public EmploymentType Type {get;  private set;}
    public DateOnly HireDate {get;  private set;}
    public Compensation EmployeeCompensation {get; private set;}
    public string DepartmentCode { get; private set; }
    public string JobCode { get; private set; }
    public List<LeaveBalance> EmployeeLeaveBalances {get; private set;}
    public List<EmergencyContact> EmergencyContacts {get; private set;} = [];
    public bool IsDeleted {get; private set;}
    public DateOnly? TermDate {get; private set;}
    public string? TermReason {get; private set;}

    public Employee(
        EmployeeNumber employeeNumber,
        string firstName,
        string lastName,
        DateOnly dateOfBirth,
        EmailAddress workEmail,
        Address homeAddress,
        EmploymentType type,
        DateOnly hireDate,
        string departmentCode,
        string jobCode,
        Compensation employeeCompensation,
        List<LeaveBalance> employeeLeaveBalances,
        string? preferredName = null,
        EmailAddress? personalEmail = null,
        PhoneNumber? phoneNumber = null
        ):base(firstName, lastName, dateOfBirth, workEmail, homeAddress, preferredName, personalEmail, phoneNumber)
    {
        // The number is issued by IEmployeeNumberGenerator (via EmployeeFactory), which knows
        // which numbers are taken. Employee can't guarantee uniqueness on its own.
        ArgumentNullException.ThrowIfNull(employeeNumber);
        ArgumentNullException.ThrowIfNull(employeeCompensation);
        ArgumentNullException.ThrowIfNull(employeeLeaveBalances);
        ArgumentException.ThrowIfNullOrWhiteSpace(departmentCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(jobCode);
        if (!Enum.IsDefined(type))
            throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown employment type.");
        if (hireDate == default)
            throw new ArgumentException("Hire date is required.", nameof(hireDate));

        EmpNo = employeeNumber;
        PositionId = Guid.NewGuid();
        Status = hireDate <= DateOnly.FromDateTime(DateTime.UtcNow) ? EmployeeStatus.Active : EmployeeStatus.Pending;
        Type = type;
        HireDate = hireDate;//DateOnly.FromDateTime(DateTime.UtcNow);
        EmployeeCompensation = employeeCompensation;
        EmployeeLeaveBalances = employeeLeaveBalances;
        DepartmentCode = departmentCode.Trim();
        JobCode = jobCode.Trim();
        IsDeleted = false;
    }

    public void AddEmergencyContact(string firstName, string lastName, Relationship relation, string? phone){
        var eContact = new EmergencyContact(firstName, lastName, relation, phone);
        EmergencyContacts.Add(eContact);
    }
}