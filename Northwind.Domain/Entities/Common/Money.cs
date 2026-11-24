public sealed record Money{
    public decimal Amount {get; private set;}
    public string Currency {get; private set;}

    public Money(decimal amount, string currency){
        Amount = amount;
        Currency = ValidateCurrency(currency);
    }

    private static string ValidateCurrency(string currency){
        if(string.IsNullOrWhiteSpace(currency))
            throw new ArgumentException("A currency value needs to be provided - null not excepted.", nameof(currency));

        var trimmed = currency.Trim();
        if(trimmed == "USD" || trimmed == "CAD"){
            return trimmed;
        }
        else{
            throw new ArgumentException("Invalid currency please insert USD or CAD.", nameof(currency));
        }
    }
}