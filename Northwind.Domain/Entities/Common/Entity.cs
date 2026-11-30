namespace Northwind.Domain;

public abstract class Entity{
    public Guid Id { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? UpdatedAtUtc { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    public Entity(){
        Id = Guid.NewGuid();
        CreatedAtUtc = DateTime.UtcNow;
    }

    public DateTime ReturnCreatedDatTimeUTC(){
        return CreatedAtUtc;
    }
}