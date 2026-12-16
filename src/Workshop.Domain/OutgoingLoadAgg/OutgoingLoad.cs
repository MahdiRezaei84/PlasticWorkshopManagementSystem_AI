using _0_Framework.Application;
using _0_Framework.Domain;
using Workshop.Domain.PersonAgg;
using Workshop.Domain.ProductTypeAgg;
using Workshop.Domain.WorkerActivityAgg;

namespace Workshop.Domain.OutgoingLoadAgg
{
    // A sale: processed material (of one ProductType) the workshop sold to a buyer, who owes the workshop its TotalAmount.
    // It works like IncomingLoad, with "loss" instead of "waste":
    // NetWeight comes from the truck scale (GrossWeight - TareWeight) or is typed in directly. It may stay empty while
    // the weight is not known yet; it is then entered later by editing.
    // The loss is deducted from the net weight (LossMode + LossValue -> LossWeight), the rest is PayableWeight,
    // and TotalAmount = PayableWeight x PricePerKg, unless it was corrected by hand (IsTotalAmountManual).
    // While the net weight, the loss (LossMode empty) or the price is not determined, the sale is "unfinalized": it has no
    // PayableWeight or TotalAmount and counts as zero in the buyer's balance.
    // All weights and amounts are calculated by OutgoingLoadApplication; this class only keeps them.
    // Sales are transactions: they are soft-deleted (IsDeleted) and can be restored.
    // A sale may have one worker wage activity ("this sale has worker wages"), exactly like an incoming load: it is added,
    // edited and removed only through the sale, always with the sale's date, net weight and product type, and is deleted
    // and restored together with the sale, so both are saved with one SaveChanges. WorkerActivities is a list because an
    // unticked (deleted) activity stays linked to the sale and a new one can be added later; GetWorkerActivity() returns
    // the one that is not deleted.
    public class OutgoingLoad : EntityBase, ISoftDeletable
    {
        public const int DescriptionMaxLength = 500;

        #region properties
        public DateTime Date { get; private set; }
        public long PersonId { get; private set; }
        public long ProductTypeId { get; private set; }
        public int? GrossWeight { get; private set; }
        public int? TareWeight { get; private set; }
        public int? NetWeight { get; private set; }
        public WasteMode? LossMode { get; private set; }
        public decimal? LossValue { get; private set; }
        public int? LossWeight { get; private set; }
        public int? PayableWeight { get; private set; }
        public decimal? PricePerKg { get; private set; }
        public decimal? TotalAmount { get; private set; }
        public bool IsTotalAmountManual { get; private set; }
        public string Description { get; private set; }
        public bool IsDeleted { get; private set; }
        public DateTime? DeletedAt { get; private set; }
        public string DeletedBy { get; private set; }
        public Person Person { get; private set; }
        public ProductType ProductType { get; private set; }
        public List<WorkerActivity> WorkerActivities { get; private set; }
        #endregion

        #region constructor
        public OutgoingLoad(DateTime date, long personId, long productTypeId, int? grossWeight, int? tareWeight, int? netWeight,
            WasteMode? lossMode, decimal? lossValue, int? lossWeight, int? payableWeight, decimal? pricePerKg,
            decimal? totalAmount, bool isTotalAmountManual, string description)
        {
            Date = date;
            PersonId = personId;
            ProductTypeId = productTypeId;
            GrossWeight = grossWeight;
            TareWeight = tareWeight;
            NetWeight = netWeight;
            LossMode = lossMode;
            LossValue = lossValue;
            LossWeight = lossWeight;
            PayableWeight = payableWeight;
            PricePerKg = pricePerKg;
            TotalAmount = totalAmount;
            IsTotalAmountManual = isTotalAmountManual;
            Description = description;
            IsDeleted = false;
            WorkerActivities = new List<WorkerActivity>();
        }
        #endregion

        #region edit
        public void Edit(DateTime date, long personId, long productTypeId, int? grossWeight, int? tareWeight, int? netWeight,
            WasteMode? lossMode, decimal? lossValue, int? lossWeight, int? payableWeight, decimal? pricePerKg,
            decimal? totalAmount, bool isTotalAmountManual, string description)
        {
            Date = date;
            PersonId = personId;
            ProductTypeId = productTypeId;
            GrossWeight = grossWeight;
            TareWeight = tareWeight;
            NetWeight = netWeight;
            LossMode = lossMode;
            LossValue = lossValue;
            LossWeight = lossWeight;
            PayableWeight = payableWeight;
            PricePerKg = pricePerKg;
            TotalAmount = totalAmount;
            IsTotalAmountManual = isTotalAmountManual;
            Description = description;
        }
        #endregion

        #region finalize
        // Batch finalization sets the loss and then the price of an unfinalized sale, without touching its other fields.
        // The weights and the total amount are calculated by OutgoingLoadApplication (LoadCalculator), like in Edit.
        public void ApplyLoss(WasteMode lossMode, decimal? lossValue, int lossWeight, int payableWeight)
        {
            LossMode = lossMode;
            LossValue = lossValue;
            LossWeight = lossWeight;
            PayableWeight = payableWeight;
        }

        // A new price means a newly calculated total, so a manual correction no longer applies.
        public void SetPrice(decimal pricePerKg, decimal totalAmount)
        {
            PricePerKg = pricePerKg;
            TotalAmount = totalAmount;
            IsTotalAmountManual = false;
        }
        #endregion

        #region delete
        // Only marks the row as deleted. WorkshopContext.SaveChanges then fills DeletedAt and DeletedBy.
        public void Delete()
        {
            IsDeleted = true;
            foreach (var activity in WorkerActivities)
                activity.Delete();
        }
        #endregion

        #region restore
        // Only the activity deleted together with the sale comes back (same DeletedAt, see WorkshopContext.SaveChanges);
        // an activity unticked earlier was deleted at another time and stays deleted.
        public void Restore()
        {
            foreach (var activity in WorkerActivities)
            {
                if (activity.IsDeleted && activity.DeletedAt == DeletedAt)
                    activity.Restore();
            }

            IsDeleted = false;
            DeletedAt = null;
            DeletedBy = null;
        }
        #endregion

        #region worker activity
        public WorkerActivity GetWorkerActivity()
        {
            return WorkerActivities.FirstOrDefault(x => !x.IsDeleted);
        }

        // Adds the worker wage activity, or edits the existing one, with the sale's current date, net weight and product type.
        // Call it after the constructor or Edit, so these are already the new ones.
        public void SetWorkerActivity(long workerId, long activityTypeId, decimal? ratePerKg, decimal? amount)
        {
            var activity = GetWorkerActivity();
            if (activity == null)
            {
                WorkerActivities.Add(new WorkerActivity(Date, workerId, activityTypeId, ProductTypeId, NetWeight, ratePerKg, amount,
                    null));
                return;
            }

            activity.Edit(Date, workerId, activityTypeId, ProductTypeId, NetWeight, ratePerKg, amount, activity.Description);
        }

        // "This sale has worker wages" was unticked: the activity is soft-deleted. It stays linked to the sale, so it can
        // never be restored on its own from the wage ledger, and restoring the sale later does not bring it back either.
        public void RemoveWorkerActivity()
        {
            var activity = GetWorkerActivity();
            if (activity == null)
                return;

            activity.Delete();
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

        #region is finalized
        // Final = the net weight, the loss (None counts as determined) and the price are all set.
        public bool IsFinalized()
        {
            return NetWeight.HasValue && LossMode.HasValue && PricePerKg.HasValue;
        }
        #endregion
    }
}
