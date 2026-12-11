using Northwind.Domain.Types;
using Northwind.Domain;

// The base class for every way an employee can be paid.
// Code elsewhere (Employee, Program.cs, reports) only ever talks to a Compensation,
// never to a specific subclass. So everything callers need must be declared here.
public abstract class Compensation
{
    public Guid Id { get; }
    public string Currency { get; }
    public DateOnly EffectiveFrom { get; }
    public PayCycle PayFrequency { get; }

    // A short name for the pay type: "Salaried", "Hourly", "Contract".
    public abstract string Kind { get; }

    protected Compensation(string currency, DateOnly effectiveDate, PayCycle payFrequency)
    {
        Id = Guid.NewGuid();
        // Run the currency through Money once so it gets the same validation and
        // formatting ("usd" -> "USD") as every amount in the subclass.
        Currency = new Money(0m, currency).Currency;
        EffectiveFrom = effectiveDate;
        PayFrequency = payFrequency;
    }

    // Gross pay for one pay period, before deductions.
    // Only entries with an Approved status are paid; all others are ignored.
    public abstract Money CalculateGrossPay(IReadOnlyList<TimeEntry> timeEntries, PayPeriod period);

    // Yearly amount, so different pay types can be compared (e.g. for salary band checks).
    public abstract Money AnnualEquivalent();

    // One human-readable line, e.g. "Salaried: 80,000.00 USD/yr, paid SemiMonthly".
    public abstract string Describe();

    // Filters a list of time entries down to the approved ones.
    protected static List<TimeEntry> ApprovedOnly(IReadOnlyList<TimeEntry> timeEntries) =>
        timeEntries.Where(entry => entry.Status == TimeEntryStatus.Approved).ToList();

    // Shared by hourly-style pay: regular hours x rate + overtime hours x rate x multiplier.
    // Which hours count as overtime is decided by the overtime policy, not here.
    protected static Money CalculateHourlyPay(
        IReadOnlyList<TimeEntry> timeEntries,
        Money hourlyRate,
        IOvertimePolicy overtimePolicy,
        decimal overtimeMultiplier)
    {
        var (regularHours, overtimeHours) = overtimePolicy.Split(ApprovedOnly(timeEntries));

        var total = regularHours * hourlyRate.Amount
                  + overtimeHours * hourlyRate.Amount * overtimeMultiplier;

        return new Money(RoundToCents(total), hourlyRate.Currency);
    }

    protected static decimal RoundToCents(decimal amount) =>
        Math.Round(amount, 2, MidpointRounding.AwayFromZero);

    // Shared input checks so every subclass rejects bad values the same way.
    protected static decimal RequirePositive(decimal value, string paramName)
    {
        if (value <= 0)
            throw new ArgumentException($"{paramName} must be greater than zero.", paramName);
        return value;
    }

    protected static decimal RequireValidMultiplier(decimal multiplier, string paramName)
    {
        if (multiplier < 1)
            throw new ArgumentException($"{paramName} must be at least 1 (overtime can't pay less than regular time).", paramName);
        return multiplier;
    }
}
