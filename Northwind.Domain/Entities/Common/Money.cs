using System.Text.RegularExpressions;

public sealed record Money{
    // ISO 4217 currency codes are always exactly three letters, e.g. "USD", "CAD", "EUR".
    // Which of those codes the company actually accepts is a business setting, not a
    // rule about money itself, so that list lives in appsettings.json (see PayrollSettings).
    private static readonly Regex Iso4217Format = new(@"^[A-Z]{3}$", RegexOptions.Compiled);

    public decimal Amount {get; private set;}
    public string Currency {get; private set;}

    public Money(decimal amount, string currency){
        Amount = Math.Round(amount, 2, MidpointRounding.ToEven);
        Currency = ValidateCurrency(currency);
    }

    private static string ValidateCurrency(string currency){
        if(string.IsNullOrWhiteSpace(currency))
            throw new ArgumentException("A currency value needs to be provided - null not accepted.", nameof(currency));

        var code = currency.Trim().ToUpperInvariant();
        if(!Iso4217Format.IsMatch(code))
            throw new ArgumentException($"'{currency}' is not a 3-letter ISO currency code such as USD or CAD.", nameof(currency));
        if(code != "USD" && code != "CAD")
            throw new ArgumentException($"'{currency}' is not a supported currency. Only USD and CAD are supported.", nameof(currency));
        return code;
    }

    // "80,000.00 USD"
    public override string ToString() => $"{Amount:N2} {Currency}";

    public static Money operator +(Money a, Money b){
        if(a.Currency != b.Currency)
            throw new InvalidOperationException($"Cannot add {a.Currency} to {b.Currency}.");
        return new Money(a.Amount + b.Amount, a.Currency);
    }
}
