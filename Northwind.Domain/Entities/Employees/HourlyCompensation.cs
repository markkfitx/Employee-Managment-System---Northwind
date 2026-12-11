public class HourlyCompensation : Compensation{

    public Money HourlyRate {get; protected set;}

    // The hours the employee is normally scheduled for each week. Used to estimate
    // a yearly amount. It does NOT decide overtime; the overtime policy does that.
    public decimal StandardHoursPerWeek {get; protected set;}

    public decimal OvertimeMultiplier {get; protected set;}
    public IOvertimePolicy OvertimePolicy {get; protected set;}

    public HourlyCompensation(
        decimal amount,
        string currency,
        DateOnly effectiveDate,
        decimal standardHoursPerWeek,
        decimal overtimeMultiplier,
        IOvertimePolicy overtimePolicy,
        PayCycle payFrequency
        ): base(currency, effectiveDate, payFrequency){
            HourlyRate = new Money(RequirePositive(amount, nameof(amount)), currency);
            StandardHoursPerWeek = RequirePositive(standardHoursPerWeek, nameof(standardHoursPerWeek));
            OvertimeMultiplier = RequireValidMultiplier(overtimeMultiplier, nameof(overtimeMultiplier));
            OvertimePolicy = overtimePolicy;
    }

    public override string Kind => "Hourly";

    public override Money CalculateGrossPay(IReadOnlyList<TimeEntry> timeEntries, PayPeriod period) =>
        CalculateHourlyPay(timeEntries, HourlyRate, OvertimePolicy, OvertimeMultiplier);

    // Rate x scheduled hours x 52 weeks.
    public override Money AnnualEquivalent() =>
        new Money(RoundToCents(HourlyRate.Amount * StandardHoursPerWeek * 52), HourlyRate.Currency);

    public override string Describe() =>
        $"{Kind}: {HourlyRate}/hr, {StandardHoursPerWeek}h/week, overtime {OvertimeMultiplier}x ({OvertimePolicy.Description}), paid {PayFrequency}";
}
