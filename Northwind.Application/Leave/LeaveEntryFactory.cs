using Northwind.Domain.Types;

namespace Northwind.Application.Leave;

// Creates leave requests, rejecting any leave type the company hasn't enabled in
// appsettings.json. Like CompensationFactory, this is where company settings meet
// the domain, so LeaveEntry itself stays free of configuration.
public sealed class LeaveEntryFactory
{
    private readonly LeaveSettings _settings;

    public LeaveEntryFactory(LeaveSettings settings)
    {
        settings.Validate();
        _settings = settings;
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

        return new LeaveEntry(employeeNumber, startDate, endDate, type, reason, halfDayStart, halfDayEnd);
    }

    public List<LeaveBalance> CreateLeaveBalances(bool frontload, DateOnly hireDate)
    {
        var balances = new List<LeaveBalance>();
        foreach(var leaveType in _settings.LeaveTypes)
        {
            decimal accrued = 0m;
            var policy = GetLeavePolicy(leaveType);
            if (frontload)
            {
                
                accrued = policy.FronLoadAccrued(hireDate, DateOnly.FromDateTime(DateTime.Now));
                balances.Add(new LeaveBalance(leaveType, accrued, 0m, 0m));
                continue;
            }
            else
            {
                // accreued, used, and pending are all zero at hire date; accruals will be added later
                accrued = policy.CalculateAccrued(hireDate, DateOnly.FromDateTime(DateTime.Now));
                balances.Add(new LeaveBalance(leaveType, accrued, 0m, 0m)); 
            }
        }

        return balances;
    }

    // LeaveSettings already holds the validated policies, keyed by type,
    // and throws if a type has no policy.
    private LeavePolicy GetLeavePolicy(LeaveType type) => _settings.GetPolicy(type);
}
