using Northwind.Domain;
using Northwind.Domain.Types;
namespace Northwind.People{

    public abstract class Person : Entity{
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

        public Person(
            string firstName,
            string lastName,
            DateOnly dateOfBirth,
            EmailAddress workEmail,
            Address homeAddress,
            string? preferredName = null,
            EmailAddress? personalEmail = null,
            PhoneNumber? phone = null
        ){
            FirstName = ValidateName(firstName, nameof(firstName));
            LastName = ValidateName(lastName, nameof(lastName));
            PreferredName = preferredName is null ? null : ValidateName(preferredName, nameof(preferredName));
            DateOfBirth = dateOfBirth;
            WorkEmail = workEmail;
            PersonalEmail = personalEmail is null ? null : personalEmail;
            HomeAddress = homeAddress;
            Phone = phone;
        }

        private static string ValidateName(string name, string paramName){
            // check length
            if(string.IsNullOrWhiteSpace(name)){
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