namespace Northwind.Application.Audit;

// Where audit entries are kept. Append-only: there is no update or delete.
//
// It's an interface so the in-memory version below can later be swapped for a
// database table (with update/delete permissions removed) without changing callers.
public interface IAuditLog
{
    void Append(AuditEntry entry);
    IReadOnlyList<AuditEntry> All { get; }
    IReadOnlyList<AuditEntry> ForEntity(string entityType, Guid entityId);
}

// Keeps entries in memory, in the order they were added. Lost when the program ends.
public sealed class InMemoryAuditLog : IAuditLog
{
    private readonly List<AuditEntry> _entries = [];
    private readonly object _lock = new();

    public void Append(AuditEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        lock (_lock)
            _entries.Add(entry);
    }

    // Copies, so callers can't change the log through the returned list.
    public IReadOnlyList<AuditEntry> All
    {
        get { lock (_lock) return _entries.ToList().AsReadOnly(); }
    }

    public IReadOnlyList<AuditEntry> ForEntity(string entityType, Guid entityId)
    {
        lock (_lock)
            return _entries.Where(e => e.EntityType == entityType && e.EntityId == entityId).ToList().AsReadOnly();
    }
}
