using _0_Framework.Domain;
using Workshop.Domain.AdvanceTypeAgg;
using Workshop.Domain.PersonAgg;

namespace Workshop.Domain.WorkerAdvanceAgg
{
    // Money (or goods such as food or a phone top-up card) the workshop gave a worker in advance of their wages.
    // It lowers the worker balance. Paying off a worker's whole balance is an ordinary advance too (there is no settlement).
    // Advances are transactions: they are soft-deleted (IsDeleted) and can be restored.
    public class WorkerAdvance : EntityBase, ISoftDeletable
    {
        public const int DescriptionMaxLength = 500;

        #region properties
        public DateTime Date { get; private set; }
        public long WorkerId { get; private set; }
        public long AdvanceTypeId { get; private set; }
        public decimal Amount { get; private set; }
        public string Description { get; private set; }
        public bool IsDeleted { get; private set; }
        public DateTime? DeletedAt { get; private set; }
        public string DeletedBy { get; private set; }
        public Person Worker { get; private set; }
        public AdvanceType AdvanceType { get; private set; }
        #endregion

        #region constructor
        public WorkerAdvance(DateTime date, long workerId, long advanceTypeId, decimal amount, string description)
        {
            Date = date;
            WorkerId = workerId;
            AdvanceTypeId = advanceTypeId;
            Amount = amount;
            Description = description;
            IsDeleted = false;
        }
        #endregion

        #region edit
        public void Edit(DateTime date, long workerId, long advanceTypeId, decimal amount, string description)
        {
            Date = date;
            WorkerId = workerId;
            AdvanceTypeId = advanceTypeId;
            Amount = amount;
            Description = description;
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
