// A contractor paid a fixed amount for each day worked (spec 2.2).
// Hours don't matter: a 4-hour day and a 10-hour day both pay one daily rate,
// so there is no overtime for contracts.
public class ContractCompensation : Compensation{

    // Paid once for each approved day worked.
    public Money DailyRate {get; protected set;}

    // The last day the contract pays for. Days worked after it pay nothing.
    public DateOnly ContractEnd {get; protected set;}

    public ContractCompensation(
        decimal amount,
        string currency,
        DateOnly effectiveDate,
        DateOnly contractEnd,
        PayCycle payFrequency
        ): base(currency, effectiveDate, payFrequency){
            if (contractEnd <= effectiveDate)
                throw new ArgumentException("Contract end must be after the effective date.", nameof(contractEnd));

            DailyRate = new Money(RequirePositive(amount, nameof(amount)), currency);
            ContractEnd = contractEnd;
    }

    public override string Kind => "Contract";

    // Approved days worked x daily rate. A day counts once if it has at least one
    // approved entry (two entries on the same day are still one day), falls inside
    // the pay period, and is on or before ContractEnd. Pending, draft or rejected
    // entries are not paid.
    public override Money CalculateGrossPay(IReadOnlyList<TimeEntry> timeEntries, PayPeriod period)
    {
        var daysWorked = ApprovedOnly(timeEntries)
            .Select(e => e.WorkDate)
            .Where(d => d >= period.PPStartDate && d <= period.PPEndDate && d <= ContractEnd)
            .Distinct()   // two entries on the same day still count as one day
            .Count();

        return new Money(RoundToCents(DailyRate.Amount * daysWorked), DailyRate.Currency);
    }

    // Daily rate x 260 working days (52 weeks x 5 days): what the contract would be
    // worth over a full year. Used to compare it with salary bands.
    public override Money AnnualEquivalent() =>
        new Money(RoundToCents(DailyRate.Amount * 260), DailyRate.Currency);

    public override string Describe() =>
        $"{Kind}: {DailyRate}/day until {ContractEnd}, paid {PayFrequency}";
}
