using Northwind.Domain;

// One employee's balance for one leave type in one year (spec 2.2).
// There is one balance per employee, leave type and year.
public sealed class LeaveBalance : Entity
{
    public EmployeeNumber EmployeeNumber { get; }
    public LeaveType Type { get; }
    public int Year { get; }

    public decimal Accrued { get; private set; }      // earned this year
    public decimal CarriedOver { get; private set; }  // brought forward from last year
    public decimal Used { get; private set; }         // approved and taken
    public decimal Pending { get; private set; }      // requested, not yet approved

    public decimal Available => Accrued + CarriedOver - Used - Pending;

    public LeaveBalance(
        EmployeeNumber employeeNumber,
        LeaveType type,
        int year,
        decimal accrued,
        decimal used,
        decimal pending,
        decimal carriedOver = 0m)
    {
        ArgumentNullException.ThrowIfNull(employeeNumber);
        if (!Enum.IsDefined(type))
            throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown leave type.");
        if (year < 1)
            throw new ArgumentOutOfRangeException(nameof(year), year, "Year is required.");
        if (carriedOver < 0)
            throw new ArgumentOutOfRangeException(nameof(carriedOver), carriedOver, "Carried-over hours cannot be negative.");

        EmployeeNumber = employeeNumber;
        Type = type;
        Year = year;
        Accrued = accrued;
        CarriedOver = carriedOver;
        Used = used;
        Pending = pending;
    }

    // Adds earned hours, but never above the cap.
    public void Accrue(decimal hours, decimal? cap)
    {
        if (hours < 0)
            throw new ArgumentException("Accrued hours must be positive.", nameof(hours));

        Accrued += hours;
        if (cap.HasValue && Accrued > cap.Value)
            Accrued = cap.Value;
    }

    // On request: moves hours into Pending. Throws if not enough are available.
    public void Reserve(decimal hours)
    {
        if (hours > Available)
            throw new InvalidOperationException($"Cannot reserve {hours} hours of {Type} leave; only {Available} hours available.");

        Pending += hours;
    }

    // On decline or cancel: gives the reserved hours back.
    public void Release(decimal hours) => Pending -= hours;

    // On approve: the reserved hours become used.
    public void Commit(decimal hours)
    {
        Pending -= hours;
        Used += hours;
    }

    // Manual HR correction. The reason will be recorded in the audit log.
    public void Adjust(decimal hours, string reason)
    {
        if (hours < 0 && Math.Abs(hours) > Available)
            throw new InvalidOperationException($"Cannot adjust {Type} leave by {hours} hours; only {Available} hours available.");

        Accrued += hours;
    }

    public string Describe() =>
        $"{Type} {Year}: {Available} hours available " +
        $"(Accrued: {Accrued}, Carried over: {CarriedOver}, Used: {Used}, Pending: {Pending})";
}
