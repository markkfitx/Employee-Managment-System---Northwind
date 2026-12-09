public sealed record PayPeriod{
    public DateOnly PPStartDate {get;}
    public DateOnly PPEndDate {get;}
    public string PayPeriodShortDesc {get;}

    public PayPeriod(DateOnly startDate, DateOnly endDate, string shortDesc){
        if (startDate == default)
            throw new ArgumentException("Pay period start date cannot be left null", nameof(startDate));
        if (endDate == default)
            throw new ArgumentException("Pay period end date cannot be left null", nameof(endDate));
        if (startDate > endDate)
            throw new ArgumentException($"Pay period start {startDate} is after its end {endDate}.", nameof(startDate));
        PPStartDate = startDate;
        PPEndDate = endDate;
        PayPeriodShortDesc = shortDesc == null || shortDesc.Trim() == string.Empty ? throw new ArgumentException("Pay period short description cannot be left null", nameof(shortDesc)) : shortDesc;
    }
}