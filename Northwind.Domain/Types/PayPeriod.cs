public sealed record PayPeriod{
    public DateOnly PPStartDate {get; private set;}
    public DateOnly PPEndDate {get; private set;}
    public string PayPeriodShortDesc {get; private set;}

    public PayPeriod(DateOnly startDate, DateOnly endDate, string shortDesc){
        PPStartDate = startDate;
        PPEndDate = endDate;
        PayPeriodShortDesc = shortDesc;
    }
}