using Northwind.People;
using Northwind.Domain.Types;


public class Employee : Person{
    public EmployeeNumber EmpNo {get; private set;}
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
        EmpNo = new EmployeeNumber();
        PositionId = Guid.NewGuid();
        Status = hireDate <= DateOnly.FromDateTime(DateTime.Now) ? EmployeeStatus.Active : EmployeeStatus.Pending;
        Type = type;
        HireDate = hireDate;//DateOnly.FromDateTime(DateTime.Now);
        EmployeeCompensation = employeeCompensation;
        EmployeeLeaveBalances = employeeLeaveBalances;
        DepartmentCode = departmentCode ?? throw new ArgumentNullException(nameof(departmentCode), "Department code cannot be null.");
        JobCode = jobCode ?? throw new ArgumentNullException(nameof(jobCode), "Job code cannot be null.");
        IsDeleted = false;
    }

    private static int GenerateNewEmployeeID(){
        return Random.Shared.Next(1,10000);
    }

    public void AddEmergencyContact(string firstName, string lastName, Relationship relation, string? phone){
        var eContact = new EmergencyContact(firstName, lastName, relation, phone);
        EmergencyContacts.Add(eContact);
    }
}