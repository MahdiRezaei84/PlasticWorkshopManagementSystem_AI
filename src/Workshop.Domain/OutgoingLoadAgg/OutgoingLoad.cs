using _0_Framework.Application;
using _0_Framework.Domain;
using Workshop.Domain.PersonAgg;
using Workshop.Domain.ProductTypeAgg;

namespace Workshop.Domain.OutgoingLoadAgg
{
    // A sale: processed material (of one ProductType) the workshop sold to a buyer, who owes the workshop its TotalAmount.
    // It works like IncomingLoad, with "loss" instead of "waste":
    // NetWeight comes from the truck scale (GrossWeight - TareWeight) or is typed in directly.
    // The loss is deducted from the net weight (LossMode + LossValue -> LossWeight), the rest is PayableWeight,
    // and TotalAmount = PayableWeight x PricePerKg, unless it was corrected by hand (IsTotalAmountManual).
    // While the loss (LossMode empty) or the price is not determined, the sale is "unfinalized": it has no
    // PayableWeight or TotalAmount and counts as zero in the buyer's balance.
    // All weights and amounts are calculated by OutgoingLoadApplication; this class only keeps them.
    // Sales are transactions: they are soft-deleted (IsDeleted) and can be restored.
    public class OutgoingLoad : EntityBase, ISoftDeletable
    {
        public const int DescriptionMaxLength = 500;

        #region properties
        public DateTime Date { get; private set; }
        public long PersonId { get; private set; }
        public long ProductTypeId { get; private set; }
        public int? GrossWeight { get; private set; }
        public int? TareWeight { get; private set; }
        public int NetWeight { get; private set; }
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
        #endregion

        #region constructor
        public OutgoingLoad(DateTime date, long personId, long productTypeId, int? grossWeight, int? tareWeight, int netWeight,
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
        }
        #endregion

        #region edit
        public void Edit(DateTime date, long personId, long productTypeId, int? grossWeight, int? tareWeight, int netWeight,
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

        #region is finalized
        // Final = both the loss (None counts as determined) and the price are set.
        public bool IsFinalized()
        {
            return LossMode.HasValue && PricePerKg.HasValue;
        }
        #endregion
    }
}
