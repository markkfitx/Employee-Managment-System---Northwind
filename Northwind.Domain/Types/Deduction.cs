public sealed record Deduction
{
    public string Name { get; }
    public Money Amount { get; }

    public Deduction(string name, decimal amount, string currency)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Deduction name cannot be null or whitespace.", nameof(name));
        if (amount < 0)
            throw new ArgumentException("Deduction amount cannot be negative.", nameof(amount));

        Name = name;
        Amount = new Money(amount, currency);
    }
}