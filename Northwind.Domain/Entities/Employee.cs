using Northwind.People;

protected enum Relation{
    Spouse,
    Child,
    Relative,
    Parent,
    Other
}

public class Employee : Person{
    public EmployeeNumber EmployeeNumber {get; protected set;}
    public EmployeeStatus Status {get; protected set;}    
    public EmploymentType Type {get;  protected set;}
    public DateTime HireDate {get;  protected set;}
    public Guid PositionId {get;  protected set;}
    protected Compensation Compensation {get; protected set;}
    public List<EmergencyContacts> EmergencyContacts {get; protected set;} = [];
    public bool IsDeleted?;
    public DateOnly? TerminationDate {get; protected set;}
    public TerminationReason? TerminationReason {get; protected set;}

    protected Employee(

    ){
        EmployeeNumber = GenerateNewEmployeeID();
        PositionId = Guid.NewGuid();
    }

    private static GenerateNewEmployeeID(){
        return Random.Shared.Next(1,10000);
    }
}