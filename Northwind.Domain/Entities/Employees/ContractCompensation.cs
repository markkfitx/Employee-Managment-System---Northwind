public class ContractCompensation : Compensation{

    public Money Dailyrate {get; protected set;}
    public DateOnly ContractEnd {get; protected set;}

    public ContractCompensation(
        decimal amount,
        string currency,
        DateOnly effectiveDate, 
        DateOnly contractEnd
        ): base(currency, effectiveDate, PayCycle.Daily){
        Dailyrate = new Money(amount, currency);
        ContractEnd = contractEnd;
    }
}