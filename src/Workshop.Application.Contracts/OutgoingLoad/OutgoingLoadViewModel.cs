using _0_Framework.Application;

namespace Workshop.Application.Contracts.OutgoingLoad
{
    // PayableWeight and TotalAmount are empty while the sale is unfinalized (net weight, loss or price not set); UnfinalizedReason then says what is missing.
    public class OutgoingLoadViewModel
    {
        public long Id { get; set; }
        public string Date { get; set; }
        public long PersonId { get; set; }
        public string PersonName { get; set; }
        public long ProductTypeId { get; set; }
        public string ProductTypeName { get; set; }
        public int? GrossWeight { get; set; }
        public int? TareWeight { get; set; }
        public int? NetWeight { get; set; }
        public WasteMode? LossMode { get; set; }
        public decimal? LossValue { get; set; }
        public int? LossWeight { get; set; }
        public int? PayableWeight { get; set; }
        public decimal? PricePerKg { get; set; }
        public decimal? TotalAmount { get; set; }
        public bool IsTotalAmountManual { get; set; }
        public bool IsFinalized { get; set; }
        public OutgoingLoadUnfinalizedReason? UnfinalizedReason { get; set; }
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
