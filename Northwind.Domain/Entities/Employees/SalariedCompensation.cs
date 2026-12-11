public class SalariedCompensation : Compensation{
    public Money AnnualSalary {get; protected set;}

    public SalariedCompensation(
        decimal amount,
        string currency,
        DateOnly effectiveDate,
        PayCycle payFrequency
        ): base(currency, effectiveDate, payFrequency){
            AnnualSalary = new Money(RequirePositive(amount, nameof(amount)), currency);
    }

    public override string Kind => "Salaried";

    // Salaried pay doesn't depend on hours worked, so the time entries are ignored.
    public override Money CalculateGrossPay(IReadOnlyList<TimeEntry> timeEntries, PayPeriod period) =>
        new Money(RoundToCents(AnnualSalary.Amount / (int)PayFrequency), AnnualSalary.Currency);

    public override Money AnnualEquivalent() => AnnualSalary;

    public override string Describe() =>
        $"{Kind}: {AnnualSalary}/yr, paid {PayFrequency}";
}
