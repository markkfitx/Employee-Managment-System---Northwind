namespace Northwind.Application.Employees;

// Issues employee numbers. Anything that hires goes through this, so no two
// employees get the same number.
//
// It's an interface so the in-memory version below can later be swapped for a
// database-backed one (e.g. a SQL sequence) without changing EmployeeFactory.
public interface IEmployeeNumberGenerator
{
    EmployeeNumber Next();
}

// Hands out 1, 2, 3, ... in order, starting after lastIssued.
//
// Numbers are only unique within one run of the program: the counter lives in
// memory, so it restarts every time. Pass the highest number already in use as
// lastIssued to continue from there. A database-backed generator removes this limit.
public sealed class SequentialEmployeeNumberGenerator : IEmployeeNumberGenerator
{
    private int _lastIssued;

    public SequentialEmployeeNumberGenerator(int lastIssued = 0)
    {
        if (lastIssued is < 0 or >= EmployeeNumber.MaxValue)
            throw new ArgumentOutOfRangeException(nameof(lastIssued), lastIssued,
                $"lastIssued must be between 0 and {EmployeeNumber.MaxValue - 1}.");
        _lastIssued = lastIssued;
    }

    public EmployeeNumber Next()
    {
        // Interlocked makes the increment safe if two threads hire at the same time,
        // so they can't both receive the same number.
        var next = Interlocked.Increment(ref _lastIssued);
        if (next > EmployeeNumber.MaxValue)
            throw new InvalidOperationException("No employee numbers left to issue.");
        return new EmployeeNumber(next);
    }
}
