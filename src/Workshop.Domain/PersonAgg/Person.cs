using _0_Framework.Domain;

namespace Workshop.Domain.PersonAgg
{
    // Anyone the workshop deals with: a supplier who brings scrap, a buyer who buys material, a worker, or more than one of these.
    // OpeningBalance is the balance carried over from the paper notebook: positive = we owe them, negative = they owe us.
    // Persons are never deleted; they are deactivated, so old records keep their person.
    public class Person : EntityBase
    {
        public const int FullNameMaxLength = 100;
        public const int PhoneMinLength = 8;
        public const int PhoneMaxLength = 11;
        public const int DescriptionMaxLength = 500;

        #region properties
        public string FullName { get; private set; }
        public string Phone { get; private set; }
        public string Description { get; private set; }
        public bool IsSupplier { get; private set; }
        public bool IsBuyer { get; private set; }
        public bool IsWorker { get; private set; }
        public decimal OpeningBalance { get; private set; }
        public bool IsActive { get; private set; }
        #endregion

        #region constructor
        public Person(string fullName, string phone, string description, bool isSupplier, bool isBuyer, bool isWorker,
            decimal openingBalance)
        {
            FullName = fullName;
            Phone = phone;
            Description = description;
            IsSupplier = isSupplier;
            IsBuyer = isBuyer;
            IsWorker = isWorker;
            OpeningBalance = openingBalance;
            IsActive = true;
        }
        #endregion

        #region edit
        public void Edit(string fullName, string phone, string description, bool isSupplier, bool isBuyer, bool isWorker,
            decimal openingBalance)
        {
            FullName = fullName;
            Phone = phone;
            Description = description;
            IsSupplier = isSupplier;
            IsBuyer = isBuyer;
            IsWorker = isWorker;
            OpeningBalance = openingBalance;
        }
        #endregion

        #region deactivate
        public void Deactivate()
        {
            IsActive = false;
        }
        #endregion

        #region activate
        public void Activate()
        {
            IsActive = true;
        }
        #endregion
    }
}
