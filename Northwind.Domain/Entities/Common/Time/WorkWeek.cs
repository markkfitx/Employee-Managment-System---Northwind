// Shared date helper so every overtime policy agrees on where a week starts.
public static class WorkWeek
{
    // Returns the Monday of the week that contains the given date.
    public static DateOnly StartOf(DateOnly date)
    {
        // DayOfWeek numbers Sunday as 0, Monday as 1 ... Saturday as 6.
        // Adding 6 and taking % 7 turns that into "days since Monday" (Monday = 0, Sunday = 6).
        var daysSinceMonday = ((int)date.DayOfWeek + 6) % 7;
        return date.AddDays(-daysSinceMonday);
    }
}
