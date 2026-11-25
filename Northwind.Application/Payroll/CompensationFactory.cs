namespace Northwind.Application.Payroll;

// Creates compensation objects using the company's settings for anything the
// caller doesn't specify. This is the one place where "company defaults" meet the
// domain classes, so the domain classes themselves contain no company-specific values.
//
// Every optional parameter below is nullable (PayCycle?, decimal?, IOvertimePolicy?).
// "null" means "the caller didn't say, use the company default", and the ?? operator
// picks the default: value ?? fallback means "value, unless it's null, then fallback".
public sealed class CompensationFactory
{
    private readonly PayrollSettings _settings;

    public CompensationFactory(PayrollSettings settings)
    {
        settings.Validate();
        _settings = settings;
    }

    public SalariedCompensation Salaried(
        decimal annualSalary,
        string currency,
        DateOnly effectiveDate,
        PayCycle? payFrequency = null)
    {
        return new SalariedCompensation(
            annualSalary,
            RequireSupportedCurrency(currency),
            effectiveDate,
            payFrequency ?? _settings.DefaultPayCycle!.Value);
    }

    public HourlyCompensation Hourly(
        decimal hourlyRate,
        string currency,
        DateOnly effectiveDate,
        decimal standardHoursPerWeek,
        PayCycle? payFrequency = null,
        decimal? overtimeMultiplier = null,
        IOvertimePolicy? overtimePolicy = null)
    {
        return new HourlyCompensation(
            hourlyRate,
            RequireSupportedCurrency(currency),
            effectiveDate,
            standardHoursPerWeek,
            overtimeMultiplier ?? _settings.DefaultOvertimeMultiplier!.Value,
            overtimePolicy ?? DefaultOvertimePolicy(),
            payFrequency ?? _settings.DefaultPayCycle!.Value);
    }

    public ContractCompensation Contract(
        decimal hourlyRate,
        string currency,
        DateOnly effectiveDate,
        DateOnly contractEnd,
        decimal expectedHoursPerWeek,
        PayCycle? payFrequency = null,
        decimal? overtimeMultiplier = null,
        IOvertimePolicy? overtimePolicy = null)
    {
        return new ContractCompensation(
            hourlyRate,
            RequireSupportedCurrency(currency),
            effectiveDate,
            contractEnd,
            expectedHoursPerWeek,
            overtimeMultiplier ?? _settings.DefaultOvertimeMultiplier!.Value,
            overtimePolicy ?? DefaultOvertimePolicy(),
            payFrequency ?? _settings.DefaultPayCycle!.Value);
    }

    // Turns the "OvertimeRule" settings into the matching policy object.
    public IOvertimePolicy DefaultOvertimePolicy()
    {
        var rule = _settings.OvertimeRule!;

        return rule.Type switch
        {
            "Weekly" => new WeeklyOvertimePolicy(rule.WeeklyThreshold),

            "DailyAndWeekly" => new DailyAndWeeklyOvertimePolicy(
                rule.DailyThreshold ?? throw new InvalidOperationException(
                    "Payroll:OvertimeRule:DailyThreshold is required when Type is DailyAndWeekly."),
                rule.WeeklyThreshold),

            _ => throw new InvalidOperationException(
                $"Unknown Payroll:OvertimeRule:Type '{rule.Type}'. Use Weekly or DailyAndWeekly."),
        };
    }

    // Money accepts any valid 3-letter code; this checks the company actually pays in it.
    private string RequireSupportedCurrency(string currency)
    {
        var code = currency.Trim().ToUpperInvariant();
        if (!_settings.SupportedCurrencies.Contains(code, StringComparer.OrdinalIgnoreCase))
            throw new ArgumentException(
                $"Currency '{currency}' is not supported. Supported: {string.Join(", ", _settings.SupportedCurrencies)}.",
                nameof(currency));
        return code;
    }
}
