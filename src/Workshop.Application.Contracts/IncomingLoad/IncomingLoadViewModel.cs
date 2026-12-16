using _0_Framework.Application;

namespace Workshop.Application.Contracts.IncomingLoad
{
    // PayableWeight and TotalAmount are empty while the load is unfinalized (net weight, waste or price not set); UnfinalizedReason then says what is missing.
    // WorkerName = the worker of the load's wage activity; empty when the load has no worker wage.
    public class IncomingLoadViewModel
    {
        public long Id { get; set; }
        public string Date { get; set; }
        public long PersonId { get; set; }
        public string PersonName { get; set; }
        public string WorkerName { get; set; }
        public int? GrossWeight { get; set; }
        public int? TareWeight { get; set; }
        public int? NetWeight { get; set; }
        public WasteMode? WasteMode { get; set; }
        public decimal? WasteValue { get; set; }
        public int? WasteWeight { get; set; }
        public int? PayableWeight { get; set; }
        public decimal? PricePerKg { get; set; }
        public decimal? TotalAmount { get; set; }
        public bool IsTotalAmountManual { get; set; }
        public bool IsFinalized { get; set; }
        public IncomingLoadUnfinalizedReason? UnfinalizedReason { get; set; }
        public string Description { get; set; }
        public string CreatedAt { get; set; }
        public string CreatedBy { get; set; }
        public string UpdatedAt { get; set; }
        public string UpdatedBy { get; set; }
        public bool IsDeleted { get; set; }
        public string DeletedAt { get; set; }
        public string DeletedBy { get; set; }
    }
}
