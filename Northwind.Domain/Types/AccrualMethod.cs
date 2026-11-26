namespace Northwind.Domain.Types;

// How an employee earns hours for a leave type.
public enum AccrualMethod
{
    // Hours are earned a little at a time, each pay period.
    PerPayPeriod,

    // The full year's hours are granted at once (at hire, then each year).
    AnnualGrant,

    // No balance is tracked; requests are never limited by hours (e.g. bereavement).
    Unlimited
}
