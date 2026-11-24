public class SalariedCompensation : Compensation{
    public Money AnnualSalary {get; protected set;}
    public SalariedCompensation(
        decimal amount,
        string currency,
        DateOnly effectiveDate
        ): base(currency, effectiveDate, PayCycle.SemiMonthly){
            AnnualSalary = new Money(amount, currency);
    }
}