public sealed class LeaveBalance
{
    public Guid Id { get; }
    public LeaveType Type { get; }
    public decimal Accrued { get; private set; }   // total earned, including carryover
    public decimal Used { get; private set; }      // approved and taken
    public decimal Pending { get; private set; }   // requested, not yet approved
    public decimal Available => Accrued - Used - Pending;
    public LeaveBalance(LeaveType type, decimal accrued, decimal used, decimal pending)
    {
        Id = Guid.NewGuid();
        Type = type;
        Accrued = accrued;
        Used = used;
        Pending = pending;
    }

    public void Accrue(decimal hours, decimal? cap)
    {
        if(hours < 0)
            throw new ArgumentException("Accrued hours must be positive.", nameof(hours));
        Accrued += hours;
        if(cap.HasValue && Accrued > cap.Value)
            Accrued = cap.Value;
    }  // add, but never above the cap
    public void Reserve(decimal hours)
    {
        if(hours > Available)
            throw new InvalidOperationException($"Cannot reserve {hours} hours of {Type} leave; only {Available} hours available.");

            Pending += hours;
    }  // on request: throws if hours > Available, otherwise Pending += hours
    public void Release(decimal hours) => Pending -= hours;   // on decline or cancel: Pending -= hours
    public void Commit(decimal hours){ 
        Pending -= hours;
        Used += hours; 
    }   // on approve: Pending -= hours, Used += hours
    public void Adjust(decimal hours, string reason)
    {
        if(hours < 0 && Math.Abs(hours) > Available)
            throw new InvalidOperationException($"Cannot adjust {Type} leave by {hours} hours; only {Available} hours available.");
        Accrued += hours;
        // log the adjustment with the reason, for audit purposes
    } // manual HR correction

    public string Describe() => $"{Type}: {Available} hours available (Accrued: {Accrued}, Used: {Used}, Pending: {Pending})";
}