using Northwind.Domain.Types;

namespace Northwind.Application.Leave;

// Mirrors the "Leave" section of appsettings.json.
//
// Each entry in Policies switches on one leave type and sets its rules. A leave
// type with no policy is not available to employees.
//
// Type and Method are bound as plain strings and converted to enums in Validate().
// We don't bind straight to the enums because the configuration binder silently
// DROPS values it can't convert, so a typo like "Vacaton" would just disappear
// instead of being reported.
public sealed class LeaveSettings
{
    public List<LeavePolicySettings> Policies { get; set; } = [];

    private Dictionary<LeaveType, LeavePolicy> _policies = [];

    // The validated policies. Only populated after Validate() has run.
    public IReadOnlyCollection<LeavePolicy> LeavePolicies => _policies.Values;
    public IReadOnlyList<LeaveType> LeaveTypes => [.. _policies.Keys];

    public void Validate()
    {
        if (Policies.Count == 0)
            throw new InvalidOperationException("Leave:Policies must contain at least one leave policy.");

        var parsed = new Dictionary<LeaveType, LeavePolicy>();
        for (var i = 0; i < Policies.Count; i++)
        {
            var entry = Policies[i];
            var where = $"Leave:Policies[{i}]";

            var type = ParseEnum<LeaveType>(entry.Type, $"{where}:Type");
            var method = ParseEnum<AccrualMethod>(entry.Method, $"{where}:Method");

            if (parsed.ContainsKey(type))
                throw new InvalidOperationException($"{where}: there is more than one policy for {type}.");

            try
            {
                parsed[type] = new LeavePolicy(type, method, entry.HoursPerYear, entry.Cap, entry.CarryoverMax);
            }
            catch (ArgumentException ex)
            {
                throw new InvalidOperationException($"{where}: {ex.Message}", ex);
            }
        }
        _policies = parsed;
    }

    public bool IsSupported(LeaveType type) => _policies.ContainsKey(type);

    public LeavePolicy GetPolicy(LeaveType type) =>
        _policies.TryGetValue(type, out var policy)
            ? policy
            : throw new InvalidOperationException($"No leave policy is configured for {type}.");

    private static T ParseEnum<T>(string? value, string where) where T : struct, Enum
    {
        // Enum.IsDefined rejects numeric strings like "7" that TryParse would otherwise accept.
        if (string.IsNullOrWhiteSpace(value)
            || !Enum.TryParse<T>(value, ignoreCase: true, out var result)
            || !Enum.IsDefined(result))
            throw new InvalidOperationException(
                $"{where} is '{value}', which is not valid. Valid values: {string.Join(", ", Enum.GetNames<T>())}.");
        return result;
    }
}

// One entry in Leave:Policies, exactly as written in appsettings.json.
// Converted into a domain LeavePolicy by LeaveSettings.Validate().
public sealed class LeavePolicySettings
{
    public string? Type { get; set; }
    public string? Method { get; set; }
    public decimal? HoursPerYear { get; set; }
    public decimal? Cap { get; set; }
    public decimal? CarryoverMax { get; set; }
}
