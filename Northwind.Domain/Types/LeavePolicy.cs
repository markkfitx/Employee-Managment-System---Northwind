namespace Northwind.Domain.Types;

// The rules for one leave type: how it is earned, how much, the most an employee
// can hold, and how much carries over into the next year.
//
// HoursPerYear is a yearly figure on purpose. Per-pay-period accrual is worked out
// from the employee's own PayCycle, so a weekly-paid and a bi-weekly-paid employee
// both earn the same amount over a year.
//
// The constructor enforces the rules, so an invalid policy can't exist.
public sealed record LeavePolicy
{
    public LeaveType Type { get; }
    public AccrualMethod Method { get; }
    public decimal HoursPerYear { get; }    // 0 for Unlimited
    public decimal? Cap { get; }            // most hours the balance can hold; null = no cap
    public decimal? CarryoverMax { get; }   // most unused hours kept at year end; null = keep all

    // Unlimited leave has no balance, so no LeaveBalance is created for it.
    public bool TracksBalance => Method != AccrualMethod.Unlimited;

    public LeavePolicy(LeaveType type, AccrualMethod method, decimal? hoursPerYear, decimal? cap, decimal? carryoverMax)
    {
        if (method == AccrualMethod.Unlimited)
        {
            if (hoursPerYear is not null || cap is not null || carryoverMax is not null)
                throw new ArgumentException($"{type}: Unlimited leave cannot have HoursPerYear, Cap or CarryoverMax.");
        }
        else
        {
            if (hoursPerYear is null or <= 0)
                throw new ArgumentException($"{type}: HoursPerYear must be greater than 0 for {method} leave.");
            if (cap is not null && cap < hoursPerYear && method == AccrualMethod.AnnualGrant)
                throw new ArgumentException($"{type}: Cap ({cap}) is less than the yearly grant ({hoursPerYear}).");
            if (cap is <= 0)
                throw new ArgumentException($"{type}: Cap must be greater than 0.");
            if (carryoverMax is < 0)
                throw new ArgumentException($"{type}: CarryoverMax cannot be negative.");
            if (carryoverMax is not null && cap is not null && carryoverMax > cap)
                throw new ArgumentException($"{type}: CarryoverMax ({carryoverMax}) cannot be more than Cap ({cap}).");
        }

        Type = type;
        Method = method;
        HoursPerYear = hoursPerYear ?? 0;
        Cap = cap;
        CarryoverMax = carryoverMax;
    }

    // Hours earned in one pay period. PayCycle values are pay periods per year
    // (BiWeekly = 26), so 120 hours a year on a bi-weekly cycle is 4.62 hours.
    public decimal HoursPerPayPeriod(PayCycle payCycle)
    {
        if (Method != AccrualMethod.PerPayPeriod)
            throw new InvalidOperationException($"{Type} leave is not accrued per pay period (it is {Method}).");
        return Math.Round(HoursPerYear / (int)payCycle, 4);
    }

    // The balance an employee keeps at year end, given what they have left.
    public decimal CarryoverFrom(decimal remainingHours)
    {
        if (remainingHours <= 0)
            return 0;
        return CarryoverMax is null ? remainingHours : Math.Min(remainingHours, CarryoverMax.Value);
    }

    public decimal FronLoadAccrued(DateOnly hireDate, DateOnly asOfDate)
    {
        if (Method == AccrualMethod.Unlimited)
            return 0;
        if (hireDate > asOfDate)
            throw new ArgumentException("Hire date cannot be after the as-of date.", nameof(hireDate));
        return Math.Min(HoursPerYear, Cap ?? HoursPerYear);
    }

    public decimal CalculateAccrued(DateOnly hireDate, DateOnly asOfDate)
    {
        if (Method == AccrualMethod.Unlimited)
            return 0;
        if (hireDate > asOfDate)
            throw new ArgumentException("Hire date cannot be after the as-of date.", nameof(hireDate));

        var yearsWorked = asOfDate.Year - hireDate.Year;
        if (asOfDate < hireDate.AddYears(yearsWorked))
            yearsWorked--;

        var accrued = Method switch
        {
            AccrualMethod.PerPayPeriod => throw new InvalidOperationException(
                $"{Type} is accrued per pay period; use AccruedThisYear(hireDate, asOfDate, payCycle)."),
            AccrualMethod.AnnualGrant => yearsWorked * HoursPerYear,
            _ => throw new InvalidOperationException($"Unknown accrual method: {Method}.")
        };

        if (Cap is not null && accrued > Cap.Value)
            accrued = Cap.Value;

        return accrued;
    }

    // Starting balance for per-pay-period leave: the hours earned in the pay periods
    // already completed this leave year. After this, each payroll run adds
    // HoursPerPayPeriod(payCycle) through LeaveBalance.Accrue.
    //
    // The leave year is the calendar year. Someone hired mid-year starts accruing on
    // their hire date. Hours from earlier years are not included: carrying them over is
    // a year-end job (see CarryoverFrom).
    //
    // Pay periods are counted as days elapsed x periods per year / 365, rounded down.
    // That is accurate enough for Weekly and BiWeekly; exact SemiMonthly or Monthly
    // counts would need the real pay dates.
    public decimal AccruedThisYear(DateOnly hireDate, DateOnly asOfDate, PayCycle payCycle)
    {
        // Throws if the policy is not PerPayPeriod.
        var hoursPerPeriod = HoursPerPayPeriod(payCycle);

        // Not started yet, so nothing earned.
        if (hireDate > asOfDate)
            return 0;

        var yearStart = new DateOnly(asOfDate.Year, 1, 1);
        var from = hireDate > yearStart ? hireDate : yearStart;

        var daysElapsed = asOfDate.DayNumber - from.DayNumber;
        var periodsCompleted = daysElapsed * (int)payCycle / 365;   // integer division: whole periods only

        var accrued = periodsCompleted * hoursPerPeriod;
        return Cap is null ? accrued : Math.Min(accrued, Cap.Value);
    }


    public string Describe() => Method switch
    {
        AccrualMethod.Unlimited => $"{Type}: unlimited",
        _ => $"{Type}: {Method}, {HoursPerYear}h/year" +
             (Cap is null ? "" : $", cap {Cap}h") +
             (CarryoverMax is null ? "" : $", carryover up to {CarryoverMax}h")
    };
}
