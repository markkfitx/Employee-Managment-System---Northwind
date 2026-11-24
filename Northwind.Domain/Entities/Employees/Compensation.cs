using Northwind.Domain.Types;
using Northwind.Domain;

public abstract class Compensation
{
    public enum PayCycle{
        Monthly = 12,
        Daily = 260,
        SemiMonthly = 24,
        BiWeekly = 26,
        Weekly = 52,
        Quarterly = 4,
        SemiAnnual = 2
    }
    public Guid Id { get; }
    public string Currency { get; }
    public DateOnly EffectiveDate { get; }
    public PayCycle PayFrequency {get;}
    //public abstract string Kind { get;}

    protected Compensation(string currency, DateOnly effectiveDate, PayCycle payFrequency)
    {
        Id = Guid.NewGuid();
        Currency = currency;
        EffectiveDate = effectiveDate;
        PayFrequency = payFrequency;
    }
/*
    // Gross pay for one pay period, before deductions.
    public abstract Money CalculateGrossPay(PayPeriod period, IReadOnlyList<TimeEntry> approvedEntries);

    // Annualised amount, used for salary band checks.
    public abstract Money AnnualEquivalent();
    */
}