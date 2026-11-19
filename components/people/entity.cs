namespace Northwind.Domain{
    public abstract class Entity{
        public Guid Id { get; private set; }
        public DateTime CreatedAtUtc { get; private set; }
        public DateTime? UpdatedAtUtc { get; private set; }
        public byte[] RowVersion { get; private set; } = [];

        protected Entity(){
            Id = Guid.NewGuid();
        }
    }
}