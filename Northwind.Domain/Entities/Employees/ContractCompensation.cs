public class ContractCompensation : Compensation{

    public Money HourlyRate {get; protected set;}

    // The hours the contract expects each week. Used to estimate a yearly amount.
    // It does NOT decide overtime; the overtime policy does that.
    public decimal ExpectedHoursPerWeek {get; protected set;}

    public decimal OvertimeMultiplier {get; protected set;}
    public IOvertimePolicy OvertimePolicy {get; protected set;}
    public DateOnly ContractEnd {get; protected set;}

    public ContractCompensation(
        decimal amount,
        string currency,
        DateOnly effectiveDate,
        DateOnly contractEnd,
        decimal expectedHoursPerWeek,
        decimal overtimeMultiplier,
        IOvertimePolicy overtimePolicy,
        PayCycle payFrequency
        ): base(currency, effectiveDate, payFrequency){
            if (contractEnd <= effectiveDate)
                throw new ArgumentException("Contract end must be after the effective date.", nameof(contractEnd));

            HourlyRate = new Money(RequirePositive(amount, nameof(amount)), currency);
            ContractEnd = contractEnd;
            ExpectedHoursPerWeek = RequirePositive(expectedHoursPerWeek, nameof(expectedHoursPerWeek));
            OvertimeMultiplier = RequireValidMultiplier(overtimeMultiplier, nameof(overtimeMultiplier));
            OvertimePolicy = overtimePolicy;
    }

    public override string Kind => "Contract";

    // Regular hours x rate + overtime hours x rate x multiplier,
    // with the overtime policy deciding which hours are which.
    public override Money CalculateGrossPay(IReadOnlyList<TimeEntry> timeEntries){
        if(ContractEnd > DateOnly.FromDateTime(DateTime.UtcNow))
            return CalculateHourlyPay(timeEntries, HourlyRate, OvertimePolicy, OvertimeMultiplier);
        else
            throw new InvalidOperationException("Contract has ended.");
    }

    // Rate x expected hours x 52 weeks: what the contract would be worth over a full year.
    public override Money AnnualEquivalent() =>
        new Money(RoundToCents(HourlyRate.Amount * ExpectedHoursPerWeek * 52), HourlyRate.Currency);

    public override string Describe() =>
        $"{Kind}: {HourlyRate}/hr until {ContractEnd}, overtime {OvertimeMultiplier}x ({OvertimePolicy.Description}), paid {PayFrequency}";
}
