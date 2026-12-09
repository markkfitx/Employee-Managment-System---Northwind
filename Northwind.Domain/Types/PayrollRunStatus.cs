// The stages of a payroll run, in order:
//   Draft      - payslips can be added and removed.
//   Calculated - every payslip is in and the totals are final for review. Can go back
//                to Draft to fix mistakes.
//   Locked     - approved and paid. Nothing can change.
public enum PayrollRunStatus
{
    Draft,
    Calculated,
    Locked
}
