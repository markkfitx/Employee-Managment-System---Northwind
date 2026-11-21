using System.Text.RegularExpressions;
namespace Northwind.Domain.Types;

public sealed record PhoneNumber{
    private static readonly Regex PhoneNumberFormat = new(@"\A(?:\+?1[-.\s]?)?\(?[2-9][0-9]{2}\)?[-.\s]?[2-9][0-9]{2}[-.\s]?[0-9]{4}\z", RegexOptions.Compiled);
    public string? Phone {get;}

    public PhoneNumber(string? phone){
        Phone = !string.IsNullOrWhiteSpace(phone) ? null : ValidatePhoneNumber(phone);
    }

    private string ValidatePhoneNumber(string value){
        var stripped = value.Trim();
        if(!PhoneNumberFormat.IsMatch(value))
            throw new ArgumentException("Phone number provided is not in the required format.", "phone");
        if(value.Length > 10 || value.Length < 10)
            throw new ArgumentException("The phone number provided must be 10 digits long.");

        return stripped;
    }

    public override string ToString() => $"+{Phone}";
}