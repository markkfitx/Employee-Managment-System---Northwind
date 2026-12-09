public sealed record PaySlip
{
    public EmployeeNumber EmployeeNumber { get; }
    public PayPeriod PayPeriod { get; }
    public Money GrossPay { get; }
    public IReadOnlyList<Deduction> Deductions { get; }
    public Money TotalDeductions { get; }
    public Money NetPay => new Money(GrossPay.Amount - TotalDeductions.Amount, GrossPay.Currency);

    public PaySlip(EmployeeNumber employeeNumber, PayPeriod payPeriod, Money grossPay, List<Deduction> deductions)
    {
        EmployeeNumber = employeeNumber ?? throw new ArgumentNullException(nameof(employeeNumber), "Employee ID cannot be left null");
        PayPeriod = payPeriod ?? throw new ArgumentNullException(nameof(payPeriod), "Pay period cannot be left null");
        GrossPay = grossPay == null ? throw new ArgumentNullException(nameof(grossPay), "Gross pay cannot be left null") : grossPay.Amount < 0 ? throw new ArgumentException("Gross pay cannot be negative", nameof(grossPay)) : grossPay;
        Deductions = (deductions ?? throw new ArgumentNullException(nameof(deductions), "Deductions cannot be left null")).ToList().AsReadOnly();
        TotalDeductions = deductions.Any(d => d is null) ? throw new ArgumentNullException(nameof(deductions), "Deductions cannot contain null values") : CalculateDeductions(deductions, grossPay.Currency);

        // A paycheck can't be negative. If deductions exceed gross pay, whoever builds the
        // payslip (the payroll run) must reduce or skip deductions and carry the shortfall
        // forward to the next pay period; the payslip itself only records the final result.
        if (TotalDeductions.Amount > GrossPay.Amount)
            throw new ArgumentException(
                $"Deductions ({TotalDeductions}) exceed gross pay ({GrossPay}). Net pay cannot be negative; " +
                "reduce the deductions and carry the shortfall forward to the next pay period.",
                nameof(deductions));
    }

    public decimal GetDeductionAmount()=> TotalDeductions.Amount;
    public decimal GetNetPay()=> NetPay.Amount;

    private Money CalculateDeductions(List<Deduction> deductions, string currency)
    {
        decimal total = 0m;
        foreach (var deduction in deductions)
        {
            if (deduction.Amount.Currency != currency)
                throw new ArgumentException(
                    $"Deduction '{deduction.Name}' is in {deduction.Amount.Currency}, but gross pay is in {currency}.",
                    nameof(deductions));
            total += deduction.Amount.Amount;
        }
        return new Money(total, currency);
    }
}