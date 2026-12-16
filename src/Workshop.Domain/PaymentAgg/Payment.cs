using _0_Framework.Domain;
using Workshop.Application.Contracts.Payment;
using Workshop.Domain.PersonAgg;

namespace Workshop.Domain.PaymentAgg
{
    // Money the workshop paid to a person (Paid) or received from a person (Received). Amount is always positive.
    // A discount is a payment row too (Method = Discount): the load amounts are never changed.
    // A direct transfer is two payment rows (Received from the payer, Paid to the payee) sharing one TransferGroupId;
    // an ordinary payment has no TransferGroupId.
    // Payments are transactions: they are soft-deleted (IsDeleted) and can be restored.
    public class Payment : EntityBase, ISoftDeletable
    {
        public const int DescriptionMaxLength = 500;

        #region properties
        public DateTime Date { get; private set; }
        public long PersonId { get; private set; }
        public PaymentDirection Direction { get; private set; }
        public decimal Amount { get; private set; }
        public PaymentMethod Method { get; private set; }
        public Guid? TransferGroupId { get; private set; }
        public string Description { get; private set; }
        public bool IsDeleted { get; private set; }
        public DateTime? DeletedAt { get; private set; }
        public string DeletedBy { get; private set; }
        public Person Person { get; private set; }
        #endregion

        #region constructor
        public Payment(DateTime date, long personId, PaymentDirection direction, decimal amount, PaymentMethod method,
            Guid? transferGroupId, string description)
        {
            Date = date;
            PersonId = personId;
            Direction = direction;
            Amount = amount;
            Method = method;
            TransferGroupId = transferGroupId;
            Description = description;
            IsDeleted = false;
        }
        #endregion

        #region edit
        // TransferGroupId is not edited: a row stays an ordinary payment or stays part of its direct transfer.
        public void Edit(DateTime date, long personId, PaymentDirection direction, decimal amount, PaymentMethod method,
            string description)
        {
            Date = date;
            PersonId = personId;
            Direction = direction;
            Amount = amount;
            Method = method;
            Description = description;
        }
        #endregion

        #region is direct transfer
        public bool IsDirectTransfer()
        {
            return TransferGroupId.HasValue;
        }
        #endregion

        #region delete
        // Only marks the row as deleted. WorkshopContext.SaveChanges then fills DeletedAt and DeletedBy.
        public void Delete()
        {
            IsDeleted = true;
        }
        #endregion

        #region restore
        public void Restore()
        {
            IsDeleted = false;
            DeletedAt = null;
            DeletedBy = null;
        }
        #endregion

        #region set deleted
        // Called only by WorkshopContext.SaveChanges, with the current user's name and the time of that save.
        public void SetDeleted(string userName, DateTime deletedAt)
        {
            IsDeleted = true;
            DeletedAt = deletedAt;
            DeletedBy = userName;
        }
        #endregion
    }
}
