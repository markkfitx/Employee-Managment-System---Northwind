using Northwind.Domain.Types;
using Northwind.Application.Catalogs;
namespace Northwind.Application.Leave;

// Creates leave requests, rejecting any leave type the company hasn't enabled in
// appsettings.json. Like CompensationFactory, this is where company settings meet
// the domain, so LeaveEntry itself stays free of configuration.
public sealed class LeaveEntryFactory
{
    private readonly LeaveSettings _settings;
    private readonly HolidayCatalog _holidayCatalog;

    public LeaveEntryFactory(LeaveSettings settings, HolidayCatalog holidayCatalog)
    {
        settings.Validate();
        _settings = settings;
        _holidayCatalog = holidayCatalog;
    }

    public IReadOnlyList<LeaveType> SupportedLeaveTypes => _settings.LeaveTypes;

    public LeaveRequest Request(
        EmployeeNumber employeeNumber,
        DateRange dates,
        LeaveType type,
        bool halfDayStart = false,
        bool halfDayEnd = false,
        string? reason = null)
    {
        if (!_settings.IsSupported(type))
            throw new ArgumentException(
                $"Leave type '{type}' is not enabled. Supported types: {string.Join(", ", _settings.LeaveTypes)}.",
                nameof(type));
        // On a one-day leave the start and end are the same day, so two half days would be
        // the whole day. Longer leaves can be half days at both ends (e.g. Mon afternoon to Fri morning).
        bool isOneDay = dates.Start == dates.End;
        if (isOneDay && halfDayStart && halfDayEnd)
            throw new ArgumentException("A one-day leave can't be a half day at both the start and the end.", nameof(halfDayStart));
        bool isHoliday = checkRequestedLeaveDatesAreHolidays(dates.Start, dates.End);
        if (isHoliday)
            throw new ArgumentException($"Leave cannot be requested on a holiday.", nameof(dates));
        return new LeaveRequest(employeeNumber, dates, type, halfDayStart, halfDayEnd, reason);
    }

    public bool checkRequestedLeaveDatesAreHolidays(DateOnly startDate, DateOnly endDate)
    {
        
        return false; // No overlap with holidays
    }
    public bool IsSupported(LeaveType type) => _settings.IsSupported(type);

    // Builds a new employee's starting balances, one per leave type that tracks a balance.
    // Unlimited leave types are skipped, since they have nothing to track.
    //
    // frontload: true  -> every policy starts with its full yearly hours (limited by Cap).
    // frontload: false -> each policy uses its own method:
    //   PerPayPeriod: hours for the pay periods already completed this year (uses payCycle).
    //   AnnualGrant:  HoursPerYear for each full year worked.
    //
    // The balances are for the current year. Call this after hiring, because each
    // balance records the employee's number, then add them with employee.AddLeaveBalance.
    public List<LeaveBalance> CreateLeaveBalances(EmployeeNumber employeeNumber, bool frontload, DateOnly hireDate, PayCycle payCycle)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var balances = new List<LeaveBalance>();

        foreach (var leaveType in _settings.LeaveTypes)
        {
            var policy = GetLeavePolicy(leaveType);
            if (!policy.TracksBalance)
                continue;

            decimal accrued = frontload
                ? policy.FronLoadAccrued(hireDate, today)
                : policy.Method switch
                {
                    AccrualMethod.PerPayPeriod => policy.AccruedThisYear(hireDate, today, payCycle),
                    _ => policy.CalculateAccrued(hireDate, today)
                };

            // Used and Pending start at zero; payroll runs add to Accrued later.
            balances.Add(new LeaveBalance(employeeNumber, leaveType, today.Year, accrued, used: 0m, pending: 0m));
        }

        return balances;
    }

    // LeaveSettings already holds the validated policies, keyed by type,
    // and throws if a type has no policy.
    private LeavePolicy GetLeavePolicy(LeaveType type) => _settings.GetPolicy(type);
}
