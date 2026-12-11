using Northwind.People;
using Northwind.Domain.Types;

public class Employee : Person
{
    // Get-only (no setter at all), so it can only be set in the constructor and never changes.
    public EmployeeNumber EmployeeNumber { get; }

    public EmploymentStatus Status { get; private set; }
    public EmploymentType Type { get; private set; }
    public DateOnly HireDate { get; private set; }
    public string DepartmentCode { get; private set; }
    public string JobCode { get; private set; }
    public EmployeeNumber? ManagerNumber { get; private set; }   // null only for the CEO
    public bool IsDeleted { get; private set; }
    public DateOnly? TerminationDate { get; private set; }       // set only when terminated
    public TerminationReason? TerminationReason { get; private set; }

    // ---- Compensation ----
    // The pay that applies now. Earlier records move to CompensationHistory when it
    // changes; they are never edited (spec 2.2). The method that changes it
    // (ChangeCompensation) comes with the compensation rules in section 3.
    public Compensation EmployeeCompensation { get; private set; }

    private readonly List<Compensation> _compensationHistory = [];
    public IReadOnlyList<Compensation> CompensationHistory => _compensationHistory.AsReadOnly();

    // ---- Lists that change over time ----
    // Each list is private, and callers get a read-only view of it. Changes go through
    // the Add/Remove methods below, so any rules for these lists live in one place.
    private readonly List<EmergencyContact> _emergencyContacts = [];
    public IReadOnlyList<EmergencyContact> EmergencyContacts => _emergencyContacts.AsReadOnly();

    private readonly List<LeaveBalance> _leaveBalances = [];
    public IReadOnlyList<LeaveBalance> EmployeeLeaveBalances => _leaveBalances.AsReadOnly();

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
        EmployeeNumber? managerNumber,
        string? preferredName = null,
        EmailAddress? personalEmail = null,
        PhoneNumber? phoneNumber = null
        ) : base(firstName, lastName, dateOfBirth, workEmail, homeAddress, preferredName, personalEmail, phoneNumber)
    {
        // The number is issued by IEmployeeNumberGenerator (via EmployeeFactory), which knows
        // which numbers are taken. Employee can't guarantee uniqueness on its own.
        ArgumentNullException.ThrowIfNull(employeeNumber);
        ArgumentNullException.ThrowIfNull(employeeCompensation);
        ArgumentException.ThrowIfNullOrWhiteSpace(departmentCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(jobCode);
        if (!Enum.IsDefined(type))
            throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown employment type.");
        if (hireDate == default)
            throw new ArgumentException("Hire date is required.", nameof(hireDate));

        EmployeeNumber = employeeNumber;
        Status = hireDate <= DateOnly.FromDateTime(DateTime.UtcNow) ? EmploymentStatus.Active : EmploymentStatus.Pending;
        Type = type;
        HireDate = hireDate;
        EmployeeCompensation = employeeCompensation;
        DepartmentCode = departmentCode.Trim();
        JobCode = jobCode.Trim();
        ManagerNumber = managerNumber;
        IsDeleted = false;
    }

    // ---- Emergency contacts ----
    // Section 3 adds the limits here: 1–3 contacts while Active.

    public void AddEmergencyContact(string firstName, string lastName, Relationship relation, string? phone)
    {
        var contact = new EmergencyContact(firstName, lastName, relation, phone);
        _emergencyContacts.Add(contact);
    }

    // EmergencyContact is a record, so a contact with the same name, relationship
    // and phone counts as the same contact.
    public void RemoveEmergencyContact(EmergencyContact contact)
    {
        ArgumentNullException.ThrowIfNull(contact);

        bool removed = _emergencyContacts.Remove(contact);
        if (!removed)
            throw new InvalidOperationException(
                $"{contact.FirstName} {contact.LastName} is not an emergency contact of {EmployeeNumber}.");
    }
    public void RemoveEmergencyContact(string firstName, string lastName)
    {
        ArgumentNullException.ThrowIfNull(firstName);
        ArgumentNullException.ThrowIfNull(lastName);

        var matches = _emergencyContacts.Where(c => c.FirstName.Equals(firstName, StringComparison.OrdinalIgnoreCase) && c.LastName.Equals(lastName, StringComparison.OrdinalIgnoreCase)).ToList();
        if(matches.Count == 0)
            throw new InvalidOperationException($"No matching contact for {firstName} {lastName}");
        if (matches.Count > 1)
            throw new InvalidOperationException($"{EmployeeNumber} has {matches.Count} contacts named {firstName} {lastName}.");

        RemoveEmergencyContact(matches[0]);
    }

    // ---- Leave balances ----
    // Added after hiring, because a balance records which employee it belongs to,
    // and the employee number only exists once the employee has been created.

    public void AddLeaveBalance(LeaveBalance balance)
    {
        ArgumentNullException.ThrowIfNull(balance);

        if (balance.EmployeeNumber != EmployeeNumber)
            throw new ArgumentException(
                $"This {balance.Type} balance belongs to {balance.EmployeeNumber}, not {EmployeeNumber}.",
                nameof(balance));

        bool alreadyHasOne = _leaveBalances.Any(b => b.Type == balance.Type && b.Year == balance.Year);
        if (alreadyHasOne)
            throw new InvalidOperationException(
                $"{EmployeeNumber} already has a {balance.Type} balance for {balance.Year}.");

        _leaveBalances.Add(balance);
    }
}
