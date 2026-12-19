using Microsoft.Extensions.Configuration;
using Northwind.Application.Leave;
using Northwind.Application.Catalogs;
using Northwind.Application.Employees;
using Northwind.Application.Payroll;
using Northwind.Domain.Types;

// Build each piece of the employee one at a time so that if one of them
// throws, the output shows exactly which step failed.

try
{
    // ---- Load company payroll settings from appsettings.json ----
    Console.WriteLine("Loading payroll settings...");
    var configuration = new ConfigurationBuilder()
        .SetBasePath(AppContext.BaseDirectory)
        .AddJsonFile("appsettings.json", optional: false)
        .Build();

    var payrollSettings = configuration.GetSection("Payroll").Get<PayrollSettings>()
        ?? throw new InvalidOperationException("appsettings.json has no 'Payroll' section.");
    // ---- Load leave settings. Unknown leave type names in the JSON throw here. ----
    var leaveSettings = configuration.GetSection("Leave").Get<LeaveSettings>()
        ?? throw new InvalidOperationException("appsettings.json has no 'Leave' section.");
    var departmentSettings = configuration.GetSection("Departments").Get<List<DepartmentSetting>>()
        ?? throw new InvalidOperationException("appsettings.json has no 'Departments' section.");
    var jobCodeSettings = configuration.GetSection("JobCodes").Get<List<JobCodeSetting>>()
        ?? throw new InvalidOperationException("appsettings.json has no 'JobCodes' section.");
    var holidaySettings = configuration.GetSection("Holidays").Get<List<HolidaySetting>>()
        ?? throw new InvalidOperationException("appsettings.json has no 'Holidays' section.");

    var compensationFactory = new CompensationFactory(payrollSettings);
    var holidayCatalog = new HolidayCatalog(holidaySettings);
    var leaveFactory = new LeaveEntryFactory(leaveSettings, holidayCatalog);
    var departmentCatalog = new DepartmentCatalog(departmentSettings);
    var jobCodeCatalog = new JobCodeCatalog(jobCodeSettings, departmentCatalog);


    // In-memory numbering restarts each run; pass the highest number already used to continue from it.
    var employeeNumbers = new SequentialEmployeeNumberGenerator(lastIssued: 0);
    var employeeFactory = new EmployeeFactory(departmentCatalog, jobCodeCatalog, employeeNumbers);

    //Console.WriteLine("Creating work email...");
    var workEmail = new EmailAddress("jane.doe@northwind.com");
    //Console.WriteLine($"  Work email: {workEmail}");

    //Console.WriteLine("Creating phone number...");
    var phone = new PhoneNumber("5195550142");
    //Console.WriteLine($"  Phone: {phone.Phone ?? "(null)"}");

    //Console.WriteLine("Creating address...");
    var address = new Address(
        line1: "123 King Street West",
        line2: "Suite 400",
        city: "Maple Shade",
        region: "NJ",
        postalCode: "08052",
        country: "US");
    //Console.WriteLine($"  Address: {address}");

    //Console.WriteLine("Creating employee...");
    // Hire() checks the department and job code against the catalogs before creating the employee.
    // Compensation is created first because the leave balances need its pay cycle.
    var compensation = compensationFactory.Salaried(80000.00m, "USD", new DateOnly(2024, 1, 8), PayCycle.Weekly);

    var employee = employeeFactory.Hire(
        firstName: "Jane",
        lastName: "Doe",
        dateOfBirth: new DateOnly(1990, 4, 15),
        workEmail: workEmail,
        homeAddress: address,
        type: EmploymentType.FullTime,
        hireDate: new DateOnly(2027, 1, 8),
        departmentCode: "ENG",
        jobCode: "SWE1",
        compensation: compensation,
        managerNumber: null,
        preferredName: "Janie",
        phoneNumber: phone);

    // Leave balances are added after hiring, because each one records the employee's number.
    var leaveBalances = leaveFactory.CreateLeaveBalances(employee.EmployeeNumber, false, new DateOnly(2024, 1, 8), compensation.PayFrequency);
    foreach (var balance in leaveBalances)
        employee.AddLeaveBalance(balance);

    //Console.WriteLine("Adding emergency contact...");
    employee.AddEmergencyContact("John", "Doe", Relationship.Parent, "5195550199");
    employee.AddEmergencyContact("Sarah", "Doe", Relationship.Spouse, "6025550199");
    employee.RemoveEmergencyContact("John", "Doe");

    Console.WriteLine();
    Console.WriteLine("=== Employee created ===");
    Console.WriteLine($"Employee no.:  {employee.EmployeeNumber}");
    Console.WriteLine($"Id:            {employee.Id}");
    Console.WriteLine($"Full name:     {employee.FullName}");
    Console.WriteLine($"Date of birth: {employee.DateOfBirth}");
    Console.WriteLine($"Work email:    {employee.WorkEmail}");
    Console.WriteLine($"Phone:         {employee.Phone?.Phone ?? "(null)"}");
    Console.WriteLine($"Address:       {employee.HomeAddress}");
    Console.WriteLine($"Type:          {employee.Type}");
    Console.WriteLine($"Status:        {employee.Status}");
    Console.WriteLine($"Hire date:     {employee.HireDate}");
    Console.WriteLine($"Department:    {employeeFactory.DepartmentOf(employee).Name} ({employee.DepartmentCode})");
    Console.WriteLine($"Job:           {employeeFactory.JobCodeOf(employee).Description} ({employee.JobCode})");
    // Works for any compensation type: Describe() and AnnualEquivalent() exist on the base class.
    Console.WriteLine($"Compensation:  {employee.EmployeeCompensation.Describe()}");
    Console.WriteLine($"Annual equiv.: {employee.EmployeeCompensation.AnnualEquivalent()}");
    Console.WriteLine($"Created at:    {employee.CreatedAtUtc}");
    foreach (var contact in employee.EmergencyContacts)
        Console.WriteLine($"Emergency:     {contact.FirstName} {contact.LastName} ({contact.Relation}), phone: {contact.Phone?.Phone ?? "(null)"}");

    // ---- Gross pay for one sample week, for each kind of compensation ----
    // Mon-Thu 10h each = 40 approved hours, plus a 6h Friday entry that is still Pending
    // (so it is not paid). 40h is not over the weekly limit, but every day is over 8h,
    // so the two overtime rules give different answers.
    var weekStart = new DateOnly(2026, 11, 16); // a Monday
    var timeEntries = new List<TimeEntry>
    {
        new(employee.EmployeeNumber, weekStart,             10, TimeEntryStatus.Approved,  null, null),
        new(employee.EmployeeNumber, weekStart.AddDays(1),  10, TimeEntryStatus.Approved,  null, null),
        new(employee.EmployeeNumber, weekStart.AddDays(2),  10, TimeEntryStatus.Approved,  null, null),
        new(employee.EmployeeNumber, weekStart.AddDays(3),  10, TimeEntryStatus.Approved,  null, null),
        new(employee.EmployeeNumber, weekStart.AddDays(4),   6, TimeEntryStatus.Submitted, null, null),
    };
    Console.WriteLine("=== Leave Balances===");
    foreach(var balance in employee.EmployeeLeaveBalances)
        Console.WriteLine($"  {balance.Describe()}");
    // ---- Sample leave request (throws if Vacation has no policy in appsettings.json) ----
    var vacation = leaveFactory.Request(employee.EmployeeNumber, new DateRange(new DateOnly(2026, 12, 21), new DateOnly(2026, 12, 24)), LeaveType.Vacation, false, false, "Holidays");
    Console.WriteLine();
    Console.WriteLine($"Leave request: {vacation.Type} {vacation.Dates.Start:d} - {vacation.Dates.End:d}, status: {vacation.LeaveStatus}");
    vacation.Submit();
    Console.WriteLine($"Status: {vacation.LeaveStatus}");

    /*var californiaRule = new DailyAndWeeklyOvertimePolicy(dailyThreshold: 8, weeklyThreshold: 40);

    // A list of the base type can hold every subclass.
    
    var compensations = new List<Compensation>
    {
        employee.EmployeeCompensation,
        compensationFactory.Hourly(25m, "CAD", weekStart, standardHoursPerWeek: 37.5m),
        compensationFactory.Contract(420m, "USD", weekStart, contractEnd: weekStart.AddMonths(6), expectedHoursPerWeek: 40),
        compensationFactory.Contract(500m, "USD", weekStart, contractEnd: weekStart.AddMonths(6), expectedHoursPerWeek: 40, overtimePolicy: californiaRule),
    };

    Console.WriteLine();
    Console.WriteLine("=== Gross pay for 40 approved hours (Mon-Thu 10h each) ===");
    foreach (var compensation in compensations)
    {
        // Same two calls for every type. No "if (compensation is ...)" needed.
        Console.WriteLine(compensation.Describe());
        Console.WriteLine($"  Gross pay: {compensation.CalculateGrossPay(timeEntries)}");
    }*/
}
catch (Exception ex)
{
    Console.WriteLine($"  FAILED: {ex.GetType().Name}: {ex.Message}");
}
