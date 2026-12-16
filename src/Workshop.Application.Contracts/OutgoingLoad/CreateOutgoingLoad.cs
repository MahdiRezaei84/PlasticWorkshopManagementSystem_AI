using _0_Framework.Application;
using Workshop.Application.Contracts.WorkerActivity;

namespace Workshop.Application.Contracts.OutgoingLoad
{
    // What the "record sale" form sends. PersonId is the buyer; ProductTypeId is what was sold.
    // GrossWeight and TareWeight come from the truck scale; when both are given the net weight is calculated from them
    // and NetWeight is ignored. Otherwise NetWeight is typed in, or left empty while it is not known yet.
    // LossMode empty = loss not determined yet. LossValue is the kilograms (Manual) or the percent (Percent).
    // PricePerKg empty = price not determined yet.
    // TotalAmount is used only when IsTotalAmountManual is ticked and the sale is final; otherwise the service calculates it.
    // WorkerWage = the optional worker wage activity of this sale (its weight is always the sale's net weight and its
    // product type always the sale's, so WorkerWage.ProductTypeId is not used here).
    public class CreateOutgoingLoad
    {
        public DateTime? Date { get; set; }
        public long PersonId { get; set; }
        public long ProductTypeId { get; set; }
        public int? GrossWeight { get; set; }
        public int? TareWeight { get; set; }
        public int? NetWeight { get; set; }
        public WasteMode? LossMode { get; set; }
        public decimal? LossValue { get; set; }
        public decimal? PricePerKg { get; set; }
        public bool IsTotalAmountManual { get; set; }
        public decimal? TotalAmount { get; set; }
        public string Description { get; set; }
        public WorkerWage WorkerWage { get; set; } = new WorkerWage();
    }
}
