// The stages of a time entry (spec 2.2):
//   Draft     - being filled in by the employee.
//   Submitted - sent to the manager with the rest of the week.
//   Approved  - accepted by the manager; only approved entries are paid.
//   Rejected  - sent back by the manager.
public enum TimeEntryStatus
{
    Draft,
    Submitted,
    Approved,
    Rejected
}
