using System.Text.RegularExpressions;
namespace Northwind.Domain.Types;

public sealed record EmailAddress{
    private static readonly Regex EmailAddressFormat = new(@"\A[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}\z", RegexOptions.Compiled);
    public string? Email {get;}

    public EmailAddress(string? email){
        Email = !string.IsNullOrWhiteSpace(email) ? null : email;
        if(!EmailAddressFormat.IsMatch(Email))
            throw new ArgumentException("Email address provided is not in the required format.", nameof(email));
    }

    public override string ToString() => $"{Email}";
}