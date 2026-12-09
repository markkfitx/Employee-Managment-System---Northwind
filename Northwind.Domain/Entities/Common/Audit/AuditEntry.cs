using System.Text.Json;

public enum AuditAction
{
    Created,
    Updated,
    StatusChanged,
    Deleted
}

// One change to one entity, recorded once and never edited.
//
// Append-only by design: every property is get-only (no set or init), so an entry
// can't be changed after it's created, not even with a `with` expression. The audit
// log only lets entries be added, never updated or removed.
//
// OldValuesJson is null for Created; NewValuesJson is null for Deleted.
public sealed record AuditEntry
{
    public Guid Id { get; }
    public string EntityType { get; }          // e.g. "PayrollRun"
    public Guid EntityId { get; }
    public AuditAction Action { get; }
    public Guid ChangedById { get; }           // the user who made the change
    public DateTime ChangedAtUtc { get; }      // set here, not by the caller, so it can't be backdated
    public DateOnly? EffectiveDate { get; }    // when the change takes effect, if different, e.g. a pay period end
    public string? OldValuesJson { get; }
    public string? NewValuesJson { get; }

    public AuditEntry(
        string entityType,
        Guid entityId,
        AuditAction action,
        Guid changedById,
        string? oldValuesJson,
        string? newValuesJson,
        DateOnly? effectiveDate = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(entityType);
        if (entityId == Guid.Empty)
            throw new ArgumentException("Entity id is required.", nameof(entityId));
        if (changedById == Guid.Empty)
            throw new ArgumentException("The user who made the change is required.", nameof(changedById));
        if (!Enum.IsDefined(action))
            throw new ArgumentOutOfRangeException(nameof(action), action, "Unknown audit action.");

        if (action == AuditAction.Created && oldValuesJson is not null)
            throw new ArgumentException("A Created entry has no old values.", nameof(oldValuesJson));
        if (action == AuditAction.Deleted && newValuesJson is not null)
            throw new ArgumentException("A Deleted entry has no new values.", nameof(newValuesJson));
        if (action != AuditAction.Created && oldValuesJson is null)
            throw new ArgumentException($"A {action} entry needs the old values.", nameof(oldValuesJson));
        if (action != AuditAction.Deleted && newValuesJson is null)
            throw new ArgumentException($"A {action} entry needs the new values.", nameof(newValuesJson));

        EnsureValidJson(oldValuesJson, nameof(oldValuesJson));
        EnsureValidJson(newValuesJson, nameof(newValuesJson));

        Id = Guid.NewGuid();
        EntityType = entityType.Trim();
        EntityId = entityId;
        Action = action;
        ChangedById = changedById;
        ChangedAtUtc = DateTime.UtcNow;
        EffectiveDate = effectiveDate;
        OldValuesJson = oldValuesJson;
        NewValuesJson = newValuesJson;
    }

    private static void EnsureValidJson(string? json, string paramName)
    {
        if (json is null)
            return;
        try
        {
            using var _ = JsonDocument.Parse(json);
        }
        catch (JsonException e)
        {
            throw new ArgumentException($"Not valid JSON: {e.Message}", paramName, e);
        }
    }
}
