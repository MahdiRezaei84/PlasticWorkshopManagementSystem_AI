namespace Workshop.Application.Contracts.WorkerActivity
{
    // Amount is empty while the activity is unfinalized; UnfinalizedReason then says what is missing.
    public class WorkerActivityViewModel
    {
        public long Id { get; set; }
        public string Date { get; set; }
        public long WorkerId { get; set; }
        public string WorkerName { get; set; }
        public long ActivityTypeId { get; set; }
        public string ActivityTypeName { get; set; }
        public long? ProductTypeId { get; set; }
        public string ProductTypeName { get; set; }
        public int? Weight { get; set; }
        public decimal? RatePerKg { get; set; }
        public decimal? Amount { get; set; }
        public bool IsFixedAmount { get; set; }
        public bool IsFinalized { get; set; }
        public UnfinalizedReason? UnfinalizedReason { get; set; }
        public string Description { get; set; }
        public long? IncomingLoadId { get; set; }
        public long? OutgoingLoadId { get; set; }
        public string CreatedAt { get; set; }
        public string CreatedBy { get; set; }
        public string UpdatedAt { get; set; }
        public string UpdatedBy { get; set; }
        public bool IsDeleted { get; set; }
        public string DeletedAt { get; set; }
        public string DeletedBy { get; set; }
    }
}
