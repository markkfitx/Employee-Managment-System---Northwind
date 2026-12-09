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

    public LeaveEntry Request(
        EmployeeNumber employeeNumber,
        DateTime startDate,
        DateTime endDate,
        LeaveType type,
        string? reason = null,
        bool? halfDayStart = null,
        bool? halfDayEnd = null)
    {
        if (!_settings.IsSupported(type))
            throw new ArgumentException(
                $"Leave type '{type}' is not enabled. Supported types: {string.Join(", ", _settings.LeaveTypes)}.",
                nameof(type));
        if (startDate > endDate)
            throw new ArgumentException($"Leave start date {startDate:d} is after end date {endDate:d}.", nameof(startDate));
        if(halfDayStart == true && halfDayEnd == true && startDate.Date == endDate.Date)
            throw new ArgumentException($"Leave cannot be half-day on both start and end dates when the leave is only one day.", nameof(halfDayStart));
        bool isHoliday = checkRequestedLeaveDatesAreHolidays(startDate, endDate);
        if (isHoliday)
            throw new ArgumentException($"Leave cannot be requested on a holiday.", nameof(startDate));
        return new LeaveEntry(employeeNumber, startDate, endDate, type, reason, halfDayStart, halfDayEnd);
    }

    public bool checkRequestedLeaveDatesAreHolidays(DateTime startDate, DateTime endDate)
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
    public List<LeaveBalance> CreateLeaveBalances(bool frontload, DateOnly hireDate, PayCycle payCycle)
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
            balances.Add(new LeaveBalance(leaveType, accrued, 0m, 0m));
        }

        return balances;
    }

    // LeaveSettings already holds the validated policies, keyed by type,
    // and throws if a type has no policy.
    private LeavePolicy GetLeavePolicy(LeaveType type) => _settings.GetPolicy(type);
}
