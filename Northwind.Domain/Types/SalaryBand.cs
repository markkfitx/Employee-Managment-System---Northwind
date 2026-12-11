// The lowest and highest annual pay allowed for a position's job level (spec 2.1).
// Compensation.AnnualEquivalent() must fall inside it (BR-20, section 3).
//
// Immutable and compared by value. Min and Max are both included, so a salary
// exactly at Min or Max is inside the band.
public sealed record SalaryBand
{
    public Money Min { get; }
    public Money Max { get; }

    public SalaryBand(Money min, Money max)
    {
        ArgumentNullException.ThrowIfNull(min);
        ArgumentNullException.ThrowIfNull(max);

        if (min.Currency != max.Currency)
            throw new ArgumentException(
                $"Min ({min}) and Max ({max}) must be in the same currency.", nameof(max));
        if (min.Amount <= 0)
            throw new ArgumentException($"Min ({min}) must be greater than 0.", nameof(min));
        if (max.Amount < min.Amount)
            throw new ArgumentException($"Max ({max}) cannot be less than Min ({min}).", nameof(max));

        Min = min;
        Max = max;
    }

    public string Currency => Min.Currency;

    // True if the amount is between Min and Max, inclusive.
    // Comparing across currencies has no meaning without an exchange rate, so it throws
    // instead of quietly answering false.
    public bool Contains(Money amount)
    {
        ArgumentNullException.ThrowIfNull(amount);
        if (amount.Currency != Currency)
            throw new ArgumentException(
                $"Cannot compare {amount} with a {Currency} salary band.", nameof(amount));

        return amount.Amount >= Min.Amount && amount.Amount <= Max.Amount;
    }

    // "60,000.00 CAD - 80,000.00 CAD"
    public override string ToString() => $"{Min} - {Max}";
}
