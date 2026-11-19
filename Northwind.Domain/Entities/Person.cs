using Northwind.Domain;
namespace Northwind.People{

    public abstract class Person : Entity{
        public Guid Id {get;}
        public DateTime CreatedAtUtc {get;}
        public abstract byte[] RowVersion {get;}

        public string FirstName { get; private set; }
        public string LastName { get; private set; }
        public string? PreferredName { get; private set; }
        public DateOnly DateOfBirth { get; private set; }
        public EmailAddress WorkEmail { get; private set; }
        public EmailAddress? PersonalEmail { get; private set; }
        public PhoneNumber? Phone { get; private set; }
        public Address HomeAddress { get; private set; }

        public string FullName => $"{PreferredName ?? FirstName} {LastName}";
        private const int _maxNameLength = 100;

         protected Person(
                string firstName,
                string lastName,
                DateOnly dateOfBirth,
                EmailAddress workEmail,
                Address homeAddress,
                string? preferredName = null,
                EmailAddress? personalEmail = null,
                PhoneNumber? phone = null)
            {
            FirstName = validateName(firstName, nameof(firstName));
            LastName = ValidateName(lastName, nameof(lastName));
            DateOfBirth = dateOfBirth;
            WorkEmail = workEmail;
            PersonalEmail = personalEmail is null ? null : ValidateName(preferredName, nameof(preferredName));
            HomeAddress = homeAddress;
            Phone = phone;
        }

        private static ValidateName(string name, paramName){
            // check length
            if(string.isNullOrWhiteSpace(name)){
                throw new ArgumentException("Name is required", paramName);
            }

            var trimmedValue = name.Trim();
            if(trimmedValue.Length > _maxNameLength){
                throw new ArgumentException("Name exceeds maximum allowed character length", paramName);
            }

            return trimmedValue;
        }
    }
}