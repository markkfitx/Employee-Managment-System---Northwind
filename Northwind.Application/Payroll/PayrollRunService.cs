using System.Text.Json;
using Northwind.Application.Audit;

namespace Northwind.Application.Payroll;

// Changes payroll runs and records an audit entry for every change.
//
// Use this instead of calling PayrollRun's methods directly, so no change goes
// unrecorded. Each method takes a snapshot of the run before and after the change
// and stores both as JSON. The effective date is the end of the run's pay period.
public sealed class PayrollRunService
{
    private const string EntityType = nameof(PayrollRun);
    private readonly IAuditLog _auditLog;

    public PayrollRunService(IAuditLog auditLog)
    {
        _auditLog = auditLog ?? throw new ArgumentNullException(nameof(auditLog));
    }

    public PayrollRun Start(PayPeriod payPeriod, EmployeeNumber runById)
    {
        var run = new PayrollRun(payPeriod, runById);
        Record(run, AuditAction.Created, runById, oldValues: null, newValues: Snapshot(run));
        return run;
    }

    public void AddPayslip(PayrollRun run, PaySlip payslip, EmployeeNumber changedById) =>
        Change(run, changedById, AuditAction.Updated, () => run.AddPayslip(payslip));

    public void RemovePayslip(PayrollRun run, EmployeeNumber employeeNumber, EmployeeNumber changedById) =>
        Change(run, changedById, AuditAction.Updated, () => run.RemovePayslip(employeeNumber));

    public void MarkCalculated(PayrollRun run, EmployeeNumber changedById) =>
        Change(run, changedById, AuditAction.StatusChanged, run.MarkCalculated);

    public void ReturnToDraft(PayrollRun run, EmployeeNumber changedById) =>
        Change(run, changedById, AuditAction.StatusChanged, run.ReturnToDraft);

    public void Lock(PayrollRun run, EmployeeNumber changedById) =>
        Change(run, changedById, AuditAction.StatusChanged, run.Lock);

    // Snapshot before, make the change, snapshot after, record both.
    // If the change throws, nothing is recorded, because nothing changed.
    private void Change(PayrollRun run, EmployeeNumber changedById, AuditAction action, Action change)
    {
        ArgumentNullException.ThrowIfNull(run);
        var before = Snapshot(run);
        change();
        Record(run, action, changedById, before, Snapshot(run));
    }

    private void Record(PayrollRun run, AuditAction action, EmployeeNumber changedById, string? oldValues, string? newValues) =>
        _auditLog.Append(new AuditEntry(
            EntityType, run.Id, action, changedById, oldValues, newValues,
            effectiveDate: run.PayPeriod.PPEndDate));

    // The values worth keeping in the audit trail, as JSON.
    private static string Snapshot(PayrollRun run) => JsonSerializer.Serialize(new
    {
        Status = run.Status.ToString(),
        PayPeriod = new
        {
            Start = run.PayPeriod.PPStartDate,
            End = run.PayPeriod.PPEndDate,
            Description = run.PayPeriod.PayPeriodShortDesc
        },
        RunById = run.RunById.ToString(),
        // Amounts are stored as numbers, not display text like "1,000.00 USD",
        // so the JSON doesn't depend on the machine's culture settings.
        Payslips = run.Payslips.Select(p => new
        {
            EmployeeNumber = p.EmployeeNumber.ToString(),
            p.GrossPay.Currency,
            Gross = p.GrossPay.Amount,
            Deductions = p.TotalDeductions.Amount,
            Net = p.NetPay.Amount
        })
    });
}
