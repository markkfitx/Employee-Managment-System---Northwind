using Northwind.Application.Catalogs;
using Northwind.Domain.Types;

namespace Northwind.Application.Employees;

// Creates employees after checking their department and job code against the
// catalogs loaded from appsettings.json. Like LeaveEntryFactory, this is where
// company settings meet the domain: Employee itself only stores the codes and
// never looks at the catalogs.
public sealed class EmployeeFactory
{
    private readonly DepartmentCatalog _departments;
    private readonly JobCodeCatalog _jobCodes;
    private readonly IEmployeeNumberGenerator _employeeNumbers;

    public EmployeeFactory(DepartmentCatalog departments, JobCodeCatalog jobCodes, IEmployeeNumberGenerator employeeNumbers)
    {
        _departments = departments ?? throw new ArgumentNullException(nameof(departments));
        _jobCodes = jobCodes ?? throw new ArgumentNullException(nameof(jobCodes));
        _employeeNumbers = employeeNumbers ?? throw new ArgumentNullException(nameof(employeeNumbers));
    }

    public Employee Hire(
        string firstName,
        string lastName,
        DateOnly dateOfBirth,
        EmailAddress workEmail,
        Address homeAddress,
        EmploymentType type,
        DateOnly hireDate,
        string departmentCode,
        string jobCode,
        Compensation compensation,
        List<LeaveBalance> leaveBalances,
        string? preferredName = null,
        EmailAddress? personalEmail = null,
        PhoneNumber? phoneNumber = null)
    {
        var department = _departments.Get(departmentCode);   // throws if the department doesn't exist
        var job = _jobCodes.Get(jobCode);                    // throws if the job code doesn't exist
        EnsureJobAllowedInDepartment(job, department);

        // Issue the number last, after every check has passed, so a failed hire doesn't use one up.
        return new Employee(
            employeeNumber: _employeeNumbers.Next(),
            firstName: firstName,
            lastName: lastName,
            dateOfBirth: dateOfBirth,
            workEmail: workEmail,
            homeAddress: homeAddress,
            type: type,
            hireDate: hireDate,
            departmentCode: department.Code,   // the catalog's spelling, e.g. "eng" becomes "ENG"
            jobCode: job.Code,
            employeeCompensation: compensation,
            employeeLeaveBalances: leaveBalances,
            preferredName: preferredName,
            personalEmail: personalEmail,
            phoneNumber: phoneNumber);
    }

    // Look up the full department / job code for an employee, e.g. to show the names.
    public Department DepartmentOf(Employee employee) => _departments.Get(employee.DepartmentCode);
    public JobCode JobCodeOf(Employee employee) => _jobCodes.Get(employee.JobCode);

    private static void EnsureJobAllowedInDepartment(JobCode job, Department department)
    {
        if (!job.IsAllowedIn(department.Code))
            throw new ArgumentException(
                $"Job code '{job.Code}' is not allowed in department '{department.Code}'. " +
                $"Allowed departments: {string.Join(", ", job.AllowedDepartments)}.");
    }
}
