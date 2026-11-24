public class HourlyCompensation : Compensation{

    public Money HourlyRate {get; protected set;}
    public decimal StandardHoursPerWeek {get; protected set;}
    public decimal OvertimeMultiplier {get; protected set;} = 1.5m;

    public HourlyCompensation(
        decimal amount,
        string currency,
        DateOnly effectiveDate,  
        decimal standardHoursPerWeek, 
        decimal overtimeMultiplier
        ): base(currency, effectiveDate, PayCycle.Weekly){
        HourlyRate = new Money(amount, currency);
        StandardHoursPerWeek = standardHoursPerWeek;
        OvertimeMultiplier = overtimeMultiplier;
    }
}