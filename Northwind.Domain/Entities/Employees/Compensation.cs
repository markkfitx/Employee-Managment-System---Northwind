using Northwind.Domain.Types;
using Northwind.Domain;

public abstract class Compensation
{
    public Guid Id { get; }
    public string Currency { get; }
    public DateOnly EffectiveFrom { get; }
    public abstract string Kind { get; }

    protected Compensation(string currency, DateOnly effectiveFrom)
    {
        Id = Guid.NewGuid();
        Currency = currency;
        EffectiveFrom = effectiveFrom;
    }

    // Gross pay for one pay period, before deductions.
    public abstract Money CalculateGrossPay(PayPeriod period, IReadOnlyList<TimeEntry> approvedEntries);

    // Annualised amount, used for salary band checks.
    public abstract Money AnnualEquivalent();
}