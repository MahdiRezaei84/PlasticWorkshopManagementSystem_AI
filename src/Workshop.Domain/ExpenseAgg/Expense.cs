using _0_Framework.Domain;
using Workshop.Domain.ExpenseTypeAgg;

namespace Workshop.Domain.ExpenseAgg
{
    // Money the workshop spent on itself (rent, electricity bill, repairs, ...).
    // It is not linked to any person and is not part of any balance; it is only for reports.
    // Expenses are transactions: they are soft-deleted (IsDeleted) and can be restored.
    public class Expense : EntityBase, ISoftDeletable
    {
        public const int DescriptionMaxLength = 500;

        #region properties
        public DateTime Date { get; private set; }
        public long ExpenseTypeId { get; private set; }
        public decimal Amount { get; private set; }
        public string Description { get; private set; }
        public bool IsDeleted { get; private set; }
        public DateTime? DeletedAt { get; private set; }
        public string DeletedBy { get; private set; }
        public ExpenseType ExpenseType { get; private set; }
        #endregion

        #region constructor
        public Expense(DateTime date, long expenseTypeId, decimal amount, string description)
        {
            Date = date;
            ExpenseTypeId = expenseTypeId;
            Amount = amount;
            Description = description;
            IsDeleted = false;
        }
        #endregion

        #region edit
        public void Edit(DateTime date, long expenseTypeId, decimal amount, string description)
        {
            Date = date;
            ExpenseTypeId = expenseTypeId;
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
