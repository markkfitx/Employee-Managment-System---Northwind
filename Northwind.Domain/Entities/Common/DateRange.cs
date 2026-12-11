// A span of whole days, Start to End, both included. Used for leave dates and
// periods of leave (spec 2.1).
//
// Immutable and compared by value: two ranges with the same Start and End are equal.
// A one-day range has Start == End.
public sealed record DateRange
{
    public DateOnly Start { get; }
    public DateOnly End { get; }

    public DateRange(DateOnly start, DateOnly end)
    {
        if (start == default)
            throw new ArgumentException("Start date is required.", nameof(start));
        if (end == default)
            throw new ArgumentException("End date is required.", nameof(end));
        if (end < start)
            throw new ArgumentException($"End date {end} is before start date {start}.", nameof(end));

        Start = start;
        End = end;
    }

    // Calendar days in the range, including both ends (Mon to Fri = 5).
    // Business days, which skip weekends and holidays, are worked out elsewhere.
    public int Days => End.DayNumber - Start.DayNumber + 1;

    // True if the date falls on or between Start and End.
    public bool Contains(DateOnly date) => date >= Start && date <= End;

    // True if the two ranges share at least one day. Ranges that only touch
    // (one ends on the 5th, the other starts on the 6th) don't overlap; ranges
    // that both include the 5th do.
    public bool Overlaps(DateRange other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return Start <= other.End && other.Start <= End;
    }

    // "2027-01-04 to 2027-01-08", or just "2027-01-04" for a one-day range.
    public override string ToString() =>
        Start == End ? $"{Start:yyyy-MM-dd}" : $"{Start:yyyy-MM-dd} to {End:yyyy-MM-dd}";
}
