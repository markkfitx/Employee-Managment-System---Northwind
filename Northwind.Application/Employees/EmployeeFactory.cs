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

    public EmployeeFactory(DepartmentCatalog departments, JobCodeCatalog jobCodes)
    {
        _departments = departments ?? throw new ArgumentNullException(nameof(departments));
        _jobCodes = jobCodes ?? throw new ArgumentNullException(nameof(jobCodes));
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

        return new Employee(
            firstName, lastName, dateOfBirth, workEmail, homeAddress, type, hireDate,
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
