using Northwind.Domain.Types;

// Build each piece of the employee one at a time so that if one of them
// throws, the output shows exactly which step failed.

try
{
    Console.WriteLine("Creating work email...");
    var workEmail = new EmailAddress("jane.doe@northwind.com");
    Console.WriteLine($"  Work email: {workEmail}");

    Console.WriteLine("Creating phone number...");
    var phone = new PhoneNumber("5195550142");
    Console.WriteLine($"  Phone: {phone.Phone ?? "(null)"}");

    Console.WriteLine("Creating address...");
    var address = new Address(
        line1: "123 King Street West",
        line2: "Suite 400",
        city: "Maple Shade",
        region: "NJ",
        postalCode: "08052",
        country: "US");
    Console.WriteLine($"  Address: {address}");

    Console.WriteLine("Creating employee...");
    var employee = new Employee(
        firstName: "Jane",
        lastName: "Doe",
        dateOfBirth: new DateOnly(1990, 4, 15),
        workEmail: workEmail,
        homeAddress: address,
        type: EmploymentType.FullTime,
        hireDate: new DateOnly(2024, 1, 8),
        employeeCompensation: new TestSalary("CAD", new DateOnly(2024, 1, 8)),
        preferredName: "Janie",
        phoneNumber: phone);

    Console.WriteLine("Adding emergency contact...");
    employee.AddEmergencyContact("John", "Doe", Relationship.Spouse, "5195550199");

    Console.WriteLine();
    Console.WriteLine("=== Employee created ===");
    Console.WriteLine($"Id:            {employee.Id}");
    Console.WriteLine($"Full name:     {employee.FullName}");
    Console.WriteLine($"Date of birth: {employee.DateOfBirth}");
    Console.WriteLine($"Work email:    {employee.WorkEmail}");
    Console.WriteLine($"Phone:         {employee.Phone?.Phone ?? "(null)"}");
    Console.WriteLine($"Address:       {employee.HomeAddress}");
    Console.WriteLine($"Type:          {employee.Type}");
    Console.WriteLine($"Status:        {employee.Status}");
    Console.WriteLine($"Hire date:     {employee.HireDate}");
    Console.WriteLine($"Compensation:  {employee.EmployeeCompensation.Kind} ({employee.EmployeeCompensation.Currency})");
    Console.WriteLine($"Created at:    {employee.CreatedAtUtc}");
    foreach (var contact in employee.EmergencyContacts)
        Console.WriteLine($"Emergency:     {contact.FirstName} {contact.LastName} ({contact.Relation}), phone: {contact.Phone?.Phone ?? "(null)"}");
}
catch (Exception ex)
{
    Console.WriteLine($"  FAILED: {ex.GetType().Name}: {ex.Message}");
}

// Compensation is abstract and there is no real subclass yet, so this
// minimal stand-in exists only so the test can construct an Employee.
sealed class TestSalary : Compensation
{
    public TestSalary(string currency, DateOnly effectiveFrom) : base(currency, effectiveFrom) { }

    public override string Kind => "Salary (test)";

    public override Money CalculateGrossPay(PayPeriod period, IReadOnlyList<TimeEntry> approvedEntries) => new Money();

    public override Money AnnualEquivalent() => new Money();
}
