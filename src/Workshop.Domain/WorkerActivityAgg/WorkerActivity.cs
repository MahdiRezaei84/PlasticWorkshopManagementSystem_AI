using _0_Framework.Domain;
using Workshop.Domain.ActivityTypeAgg;
using Workshop.Domain.PersonAgg;
using Workshop.Domain.ProductTypeAgg;

namespace Workshop.Domain.WorkerActivityAgg
{
    // One job a worker did (grinding, loading, a bonus, ...) and the wage the workshop owes for it.
    // By weight: Amount = Weight x RatePerKg. While the weight or the rate is not known, both may stay empty and so does
    // Amount: the activity is "unfinalized" and counts as zero in the worker balance.
    // Fixed amount (e.g. a bonus): no weight and no rate, only Amount.
    // The amount is always calculated by WorkerActivityApplication; this class only keeps it.
    // Activities are transactions: they are soft-deleted (IsDeleted) and can be restored.
    // IncomingLoadId is set when the activity was recorded with an incoming load (its wage for that load). Such an activity
    // belongs to the load: it is created, edited, deleted and restored only through IncomingLoad; only its rate may be
    // completed on its own (CompleteRate).
    // OutgoingLoadId is the same for an activity recorded with a sale; it then belongs to the sale in the same way.
    // An activity never belongs to both (a check constraint in WorkerActivityMapping).
    public class WorkerActivity : EntityBase, ISoftDeletable
    {
        public const int DescriptionMaxLength = 500;

        #region properties
        public DateTime Date { get; private set; }
        public long WorkerId { get; private set; }
        public long ActivityTypeId { get; private set; }
        public long? ProductTypeId { get; private set; }
        public int? Weight { get; private set; }
        public decimal? RatePerKg { get; private set; }
        public decimal? Amount { get; private set; }
        // Not set by the constructor: EF Core fills it when IncomingLoad.SetWorkerActivity adds the activity to the load.
        public long? IncomingLoadId { get; private set; }
        // Not set by the constructor: EF Core fills it when OutgoingLoad.SetWorkerActivity adds the activity to the sale.
        public long? OutgoingLoadId { get; private set; }
        public string Description { get; private set; }
        public bool IsDeleted { get; private set; }
        public DateTime? DeletedAt { get; private set; }
        public string DeletedBy { get; private set; }
        public Person Worker { get; private set; }
        public ActivityType ActivityType { get; private set; }
        public ProductType ProductType { get; private set; }
        #endregion

        #region constructor
        public WorkerActivity(DateTime date, long workerId, long activityTypeId, long? productTypeId, int? weight,
            decimal? ratePerKg, decimal? amount, string description)
        {
            Date = date;
            WorkerId = workerId;
            ActivityTypeId = activityTypeId;
            ProductTypeId = productTypeId;
            Weight = weight;
            RatePerKg = ratePerKg;
            Amount = amount;
            Description = description;
            IsDeleted = false;
        }
        #endregion

        #region edit
        public void Edit(DateTime date, long workerId, long activityTypeId, long? productTypeId, int? weight,
            decimal? ratePerKg, decimal? amount, string description)
        {
            Date = date;
            WorkerId = workerId;
            ActivityTypeId = activityTypeId;
            ProductTypeId = productTypeId;
            Weight = weight;
            RatePerKg = ratePerKg;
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

        #region complete rate
        // Sets the rate of an activity that belongs to a load (its weight always comes from the load).
        public void CompleteRate(decimal? ratePerKg, decimal? amount)
        {
            RatePerKg = ratePerKg;
            Amount = amount;
        }
        #endregion

        #region complete
        // Batch finalization: sets the weight and the rate of an unfinalized by-weight activity together with the amount
        // calculated by WorkerActivityApplication. An activity of a load or a sale keeps its own weight (the load's net weight).
        public void Complete(int weight, decimal ratePerKg, decimal amount)
        {
            Weight = weight;
            RatePerKg = ratePerKg;
            Amount = amount;
        }
        #endregion

        #region is from incoming load
        public bool IsFromIncomingLoad()
        {
            return IncomingLoadId.HasValue;
        }
        #endregion

        #region is from outgoing load
        public bool IsFromOutgoingLoad()
        {
            return OutgoingLoadId.HasValue;
        }
        #endregion

        #region is finalized
        // Final = the wage amount is known.
        public bool IsFinalized()
        {
            return Amount.HasValue;
        }
        #endregion
    }
}
