using Northwind.Domain.Types;

public sealed record EmergencyContact{

    public string FirstName {get; private set;}
    public string LastName {get; private set;}
    public PhoneNumber? Phone {get; private set;}
    public Relationship Relation {get; private set;}

    public EmergencyContact(string fName, string lName, Relationship relation, string? phone = null){
        FirstName = fName;
        LastName = lName;
        // No phone given means no PhoneNumber, rather than an empty one.
        Phone = string.IsNullOrWhiteSpace(phone) ? null : new PhoneNumber(phone);
        Relation = relation;
    }
}