using Northwind.Domain;

// One payroll run: the payslips for every employee paid in one pay period.
//
// The status controls what can change:
//   Draft      -> AddPayslip, RemovePayslip, MarkCalculated
//   Calculated -> ReturnToDraft, Lock
//   Locked     -> nothing (final)
//
// The run doesn't write audit entries itself; PayrollRunService does that around
// each call, so the Domain layer doesn't depend on how the audit log is stored.
public sealed class PayrollRun : Entity
{
    private readonly List<PaySlip> _payslips = [];

    public PayPeriod PayPeriod { get; }
    public PayrollRunStatus Status { get; private set; }
    public Guid RunById { get; }      // the user who started the run
    public IReadOnlyList<PaySlip> Payslips => _payslips.AsReadOnly();

    public PayrollRun(PayPeriod payPeriod, Guid runById)
    {
        PayPeriod = payPeriod ?? throw new ArgumentNullException(nameof(payPeriod), "Pay period cannot be null.");
        if (runById == Guid.Empty)
            throw new ArgumentException("The user starting the run is required.", nameof(runById));

        RunById = runById;
        Status = PayrollRunStatus.Draft;
    }

    public void AddPayslip(PaySlip payslip)
    {
        ArgumentNullException.ThrowIfNull(payslip);
        EnsureStatus(PayrollRunStatus.Draft, "add a payslip");

        if (payslip.PayPeriod != PayPeriod)
            throw new ArgumentException(
                $"Payslip is for pay period '{payslip.PayPeriod.PayPeriodShortDesc}', but this run is for '{PayPeriod.PayPeriodShortDesc}'.",
                nameof(payslip));
        if (_payslips.Any(p => p.EmployeeNumber == payslip.EmployeeNumber))
            throw new InvalidOperationException($"Employee {payslip.EmployeeNumber} already has a payslip in this run.");

        _payslips.Add(payslip);
    }

    public void RemovePayslip(EmployeeNumber employeeNumber)
    {
        ArgumentNullException.ThrowIfNull(employeeNumber);
        EnsureStatus(PayrollRunStatus.Draft, "remove a payslip");

        if (_payslips.RemoveAll(p => p.EmployeeNumber == employeeNumber) == 0)
            throw new InvalidOperationException($"Employee {employeeNumber} has no payslip in this run.");
    }

    public void MarkCalculated()
    {
        EnsureStatus(PayrollRunStatus.Draft, "mark it calculated");
        if (_payslips.Count == 0)
            throw new InvalidOperationException("A payroll run needs at least one payslip before it can be calculated.");
        Status = PayrollRunStatus.Calculated;
    }

    // Reopens a calculated run so mistakes can be fixed before it is locked.
    public void ReturnToDraft()
    {
        EnsureStatus(PayrollRunStatus.Calculated, "return it to draft");
        Status = PayrollRunStatus.Draft;
    }

    public void Lock()
    {
        EnsureStatus(PayrollRunStatus.Calculated, "lock it");
        Status = PayrollRunStatus.Locked;
    }

    private void EnsureStatus(PayrollRunStatus required, string action)
    {
        if (Status != required)
            throw new InvalidOperationException($"Cannot {action}: the run is {Status}, but must be {required}.");
    }
}
