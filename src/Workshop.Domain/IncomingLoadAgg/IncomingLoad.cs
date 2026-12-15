using _0_Framework.Application;
using _0_Framework.Domain;
using Workshop.Domain.PersonAgg;
using Workshop.Domain.WorkerActivityAgg;

namespace Workshop.Domain.IncomingLoadAgg
{
    // A load of scrap a supplier brought to the workshop (a purchase): the workshop owes the supplier its TotalAmount.
    // NetWeight comes from the truck scale (GrossWeight - TareWeight) or is typed in directly.
    // The waste is deducted from the net weight (WasteMode + WasteValue -> WasteWeight), the rest is PayableWeight,
    // and TotalAmount = PayableWeight x PricePerKg, unless it was corrected by hand (IsTotalAmountManual).
    // While the waste (WasteMode empty) or the price is not determined, the load is "unfinalized": it has no
    // PayableWeight or TotalAmount and counts as zero in the supplier's balance.
    // All weights and amounts are calculated by IncomingLoadApplication; this class only keeps them.
    // Loads are transactions: they are soft-deleted (IsDeleted) and can be restored.
    // A load may have one worker wage activity ("this load has worker wages"). It is added, edited and removed only through
    // the load, always with the load's date and net weight, and is deleted and restored together with the load, so both are
    // saved with one SaveChanges. WorkerActivities holds it as a list because that is how EF Core keeps the relation;
    // GetWorkerActivity() returns the one that is not deleted.
    public class IncomingLoad : EntityBase, ISoftDeletable
    {
        public const int DescriptionMaxLength = 500;

        #region properties
        public DateTime Date { get; private set; }
        public long PersonId { get; private set; }
        public int? GrossWeight { get; private set; }
        public int? TareWeight { get; private set; }
        public int NetWeight { get; private set; }
        public WasteMode? WasteMode { get; private set; }
        public decimal? WasteValue { get; private set; }
        public int? WasteWeight { get; private set; }
        public int? PayableWeight { get; private set; }
        public decimal? PricePerKg { get; private set; }
        public decimal? TotalAmount { get; private set; }
        public bool IsTotalAmountManual { get; private set; }
        public string Description { get; private set; }
        public bool IsDeleted { get; private set; }
        public DateTime? DeletedAt { get; private set; }
        public string DeletedBy { get; private set; }
        public Person Person { get; private set; }
        public List<WorkerActivity> WorkerActivities { get; private set; }
        #endregion

        #region constructor
        public IncomingLoad(DateTime date, long personId, int? grossWeight, int? tareWeight, int netWeight, WasteMode? wasteMode,
            decimal? wasteValue, int? wasteWeight, int? payableWeight, decimal? pricePerKg, decimal? totalAmount,
            bool isTotalAmountManual, string description)
        {
            Date = date;
            PersonId = personId;
            GrossWeight = grossWeight;
            TareWeight = tareWeight;
            NetWeight = netWeight;
            WasteMode = wasteMode;
            WasteValue = wasteValue;
            WasteWeight = wasteWeight;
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
        public void Edit(DateTime date, long personId, int? grossWeight, int? tareWeight, int netWeight, WasteMode? wasteMode,
            decimal? wasteValue, int? wasteWeight, int? payableWeight, decimal? pricePerKg, decimal? totalAmount,
            bool isTotalAmountManual, string description)
        {
            Date = date;
            PersonId = personId;
            GrossWeight = grossWeight;
            TareWeight = tareWeight;
            NetWeight = netWeight;
            WasteMode = wasteMode;
            WasteValue = wasteValue;
            WasteWeight = wasteWeight;
            PayableWeight = payableWeight;
            PricePerKg = pricePerKg;
            TotalAmount = totalAmount;
            IsTotalAmountManual = isTotalAmountManual;
            Description = description;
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
        // The activities still linked to a deleted load were deleted with it (an unticked one is unlinked), so all come back.
        public void Restore()
        {
            IsDeleted = false;
            DeletedAt = null;
            DeletedBy = null;
            foreach (var activity in WorkerActivities)
                activity.Restore();
        }
        #endregion

        #region worker activity
        public WorkerActivity GetWorkerActivity()
        {
            return WorkerActivities.FirstOrDefault(x => !x.IsDeleted);
        }

        // Adds the worker wage activity, or edits the existing one, with the load's current date and net weight.
        // Call it after the constructor or Edit, so the date and net weight are already the new ones.
        public void SetWorkerActivity(long workerId, long activityTypeId, long? productTypeId, decimal? ratePerKg, decimal? amount)
        {
            var activity = GetWorkerActivity();
            if (activity == null)
            {
                WorkerActivities.Add(new WorkerActivity(Date, workerId, activityTypeId, productTypeId, NetWeight, ratePerKg, amount, null));
                return;
            }

            activity.Edit(Date, workerId, activityTypeId, productTypeId, NetWeight, ratePerKg, amount, activity.Description);
        }

        // "This load has worker wages" was unticked: the activity is soft-deleted and unlinked from the load,
        // so restoring the load later never brings it back.
        public void RemoveWorkerActivity()
        {
            var activity = GetWorkerActivity();
            if (activity == null)
                return;

            activity.Delete();
            WorkerActivities.Remove(activity);
        }
        #endregion

        #region set deleted
        // Called only by WorkshopContext.SaveChanges, with the current user's name.
        public void SetDeleted(string userName)
        {
            IsDeleted = true;
            DeletedAt = DateTime.Now;
            DeletedBy = userName;
        }
        #endregion

        #region is finalized
        // Final = both the waste (None counts as determined) and the price are set.
        public bool IsFinalized()
        {
            return WasteMode.HasValue && PricePerKg.HasValue;
        }
        #endregion
    }
}
