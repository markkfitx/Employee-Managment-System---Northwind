using System.Text.RegularExpressions;
namespace Northwind.Domain.Types;

public sealed record EmailAddress{
    private static readonly Regex EmailAddressFormat = new(@"\A[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}\z", RegexOptions.Compiled);
    public string Value {get;}

    public EmailAddress(string email){
        if(!EmailAddressFormat.IsMatch(email ?? ""))
            throw new ArgumentException("Email address provided is not in the required format.", nameof(email));
        if(email is not null && email.Length > 254)
            throw new ArgumentException("Email address provided exceeds the maximum length of 254 characters.", nameof(email));
        Value = string.IsNullOrWhiteSpace(email) ? throw new ArgumentException("Email address is required.", nameof(email)) : email.ToLowerInvariant();
    }

    public override string ToString() => $"{Value}";
}