// An overtime policy answers one question: of the hours worked, how many are regular
// and how many are overtime? Different provinces, states and contracts answer it
// differently, so each answer is its own class that implements this interface.
// Compensation classes only depend on the interface, so adding a new rule never
// requires changing them.
public interface IOvertimePolicy
{
    // Short label for display, e.g. "Weekly over 40h".
    string Description { get; }

    // Splits worked hours into regular and overtime portions.
    // The caller passes approved entries only.
    (decimal regular, decimal overtime) Split(IReadOnlyList<TimeEntry> approvedEntries);
}
