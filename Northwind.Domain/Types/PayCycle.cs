// How often an employee is paid. Each value is the number of pay periods in a year,
// so (int)PayCycle.BiWeekly == 26 can be used directly in pay calculations.
public enum PayCycle
{
    Monthly = 12,
    Daily = 260,
    SemiMonthly = 24,
    BiWeekly = 26,
    Weekly = 52,
    Quarterly = 4,
    SemiAnnual = 2
}
