// Overtime is any hours over a weekly threshold (e.g. 40 in most US states, 44 in Ontario).
// Weeks run Monday to Sunday and are counted separately, so in a two-week pay period
// with 35 hours one week and 45 the next, 5 hours are overtime (not 0).
public sealed class WeeklyOvertimePolicy : IOvertimePolicy
{
    public decimal WeeklyThreshold { get; }

    public WeeklyOvertimePolicy(decimal weeklyThreshold)
    {
        if (weeklyThreshold <= 0)
            throw new ArgumentException("Weekly threshold must be greater than zero.", nameof(weeklyThreshold));

        WeeklyThreshold = weeklyThreshold;
    }

    public string Description => $"Weekly over {WeeklyThreshold}h";

    public (decimal regular, decimal overtime) Split(IReadOnlyList<TimeEntry> approvedEntries)
    {
        decimal regular = 0m;
        decimal overtime = 0m;

        var hoursPerWeek = approvedEntries
            .GroupBy(entry => WorkWeek.StartOf(entry.WorkDate))
            .Select(week => week.Sum(entry => (decimal)entry.Hours));

        foreach (var hours in hoursPerWeek)
        {
            var regularThisWeek = Math.Min(hours, WeeklyThreshold);
            regular += regularThisWeek;
            overtime += hours - regularThisWeek;
        }

        return (regular, overtime);
    }
}
