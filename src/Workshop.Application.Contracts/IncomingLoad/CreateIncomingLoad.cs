using _0_Framework.Application;
using Workshop.Application.Contracts.WorkerActivity;

namespace Workshop.Application.Contracts.IncomingLoad
{
    // What the "record incoming load" form sends. PersonId is the supplier.
    // GrossWeight and TareWeight come from the truck scale; when both are given the net weight is calculated from them
    // and NetWeight is ignored. Otherwise NetWeight is typed in, or left empty while it is not known yet.
    // WasteMode empty = waste not determined yet. WasteValue is the kilograms (Manual) or the percent (Percent).
    // PricePerKg empty = price not determined yet.
    // TotalAmount is used only when IsTotalAmountManual is ticked and the load is final; otherwise the service calculates it.
    // WorkerWage = the optional worker wage activity of this load (its weight is always the load's net weight).
    public class CreateIncomingLoad
    {
        public DateTime? Date { get; set; }
        public long PersonId { get; set; }
        public int? GrossWeight { get; set; }
        public int? TareWeight { get; set; }
        public int? NetWeight { get; set; }
        public WasteMode? WasteMode { get; set; }
        public decimal? WasteValue { get; set; }
        public decimal? PricePerKg { get; set; }
        public bool IsTotalAmountManual { get; set; }
        public decimal? TotalAmount { get; set; }
        public string Description { get; set; }
        public WorkerWage WorkerWage { get; set; } = new WorkerWage();
    }
}
