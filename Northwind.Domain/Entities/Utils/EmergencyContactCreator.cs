using Northwind.Employee;

public class EmergencyContactGenerator(string firsName, string lastName, Relation relation, PhoneNumber phone){
    EmergencyContacts.add({
        FirstName: firsName,
        LastName: lastName,
        Relationship: relation,
        ContactNumber: phone
    });
}