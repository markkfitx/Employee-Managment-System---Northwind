// Overtime from two rules combined, as in California:
//   1. Any hours over the daily threshold (e.g. 8) in a single day are overtime.
//   2. Regular hours that add up past the weekly threshold (e.g. 40) are also overtime.
// An hour is never counted twice: rule 2 only looks at hours rule 1 left as regular.
//
// Example week: Mon-Thu 10h each, Fri 8h (48h total)
//   Rule 1: 2h overtime on each of Mon-Thu = 8h overtime, 40h regular left
//   Rule 2: 40h regular is not over 40, so nothing more
//   Result: 40 regular, 8 overtime
//
// (California also pays double time past 12h a day; that would be another policy.)
public sealed class DailyAndWeeklyOvertimePolicy : IOvertimePolicy
{
    public decimal DailyThreshold { get; }
    public decimal WeeklyThreshold { get; }

    public DailyAndWeeklyOvertimePolicy(decimal dailyThreshold, decimal weeklyThreshold)
    {
        if (dailyThreshold <= 0)
            throw new ArgumentException("Daily threshold must be greater than zero.", nameof(dailyThreshold));
        if (weeklyThreshold <= 0)
            throw new ArgumentException("Weekly threshold must be greater than zero.", nameof(weeklyThreshold));

        DailyThreshold = dailyThreshold;
        WeeklyThreshold = weeklyThreshold;
    }

    public string Description => $"Daily over {DailyThreshold}h, weekly over {WeeklyThreshold}h";

    public (decimal regular, decimal overtime) Split(IReadOnlyList<TimeEntry> approvedEntries)
    {
        decimal regular = 0m;
        decimal overtime = 0m;

        var weeks = approvedEntries.GroupBy(entry => WorkWeek.StartOf(entry.WorkDate));

        foreach (var week in weeks)
        {
            decimal regularThisWeek = 0m;

            // Rule 1: split each day at the daily threshold.
            var hoursPerDay = week
                .GroupBy(entry => entry.WorkDate)
                .Select(day => day.Sum(entry => (decimal)entry.Hours));

            foreach (var hours in hoursPerDay)
            {
                var regularToday = Math.Min(hours, DailyThreshold);
                regularThisWeek += regularToday;
                overtime += hours - regularToday;
            }

            // Rule 2: regular hours past the weekly threshold become overtime too.
            var weeklyExcess = Math.Max(0m, regularThisWeek - WeeklyThreshold);
            regular += regularThisWeek - weeklyExcess;
            overtime += weeklyExcess;
        }

        return (regular, overtime);
    }
}
