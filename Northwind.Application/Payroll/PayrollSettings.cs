namespace Northwind.Application.Payroll;

// Mirrors the "Payroll" section of appsettings.json. The configuration binder
// matches each JSON key to the property with the same name and fills it in.
//
// None of these have default values on purpose: if a setting is missing from the
// file, Validate() reports it instead of silently falling back to a hard-coded value.
public sealed class PayrollSettings
{
    public PayCycle? DefaultPayCycle { get; set; }
    public decimal? DefaultOvertimeMultiplier { get; set; }
    public List<string> SupportedCurrencies { get; set; } = [];
    public OvertimeRuleSettings? OvertimeRule { get; set; }

    public void Validate()
    {
        if (DefaultPayCycle is null)
            throw new InvalidOperationException("Payroll:DefaultPayCycle is missing from appsettings.json.");
        if (DefaultOvertimeMultiplier is null)
            throw new InvalidOperationException("Payroll:DefaultOvertimeMultiplier is missing from appsettings.json.");
        if (SupportedCurrencies.Count == 0)
            throw new InvalidOperationException("Payroll:SupportedCurrencies must list at least one currency.");
        if (OvertimeRule is null)
            throw new InvalidOperationException("Payroll:OvertimeRule is missing from appsettings.json.");
    }
}

// The "OvertimeRule" part of the settings. Type picks which IOvertimePolicy to build.
public sealed class OvertimeRuleSettings
{
    public string Type { get; set; } = "";          // "Weekly" or "DailyAndWeekly"
    public decimal WeeklyThreshold { get; set; }    // used by both types
    public decimal? DailyThreshold { get; set; }    // only used by "DailyAndWeekly"
}
